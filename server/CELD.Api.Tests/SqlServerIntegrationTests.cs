
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CELD.Api.Data;
using Xunit;

public class SqlServerIntegrationTests
{
    [Fact]
    public async Task SqlServer_competing_students_cannot_create_two_active_reservations()
    {
        // Arrange: iniciar el contexto de pruebas SQL Server.
        await using var testContext = await SqlServerApiTestContext.CreateAsync();
        await testContext.ClearReservationDataAsync();

        using var student1 = await testContext.SignInAsAsync(
            "student1",
            testContext.Student1Password);

        using var student2 = await testContext.SignInAsAsync(
            "student2",
            testContext.Student2Password);

        // Act: ambos estudiantes intentan reservar el mismo equipo.
        var attempts = await Task.WhenAll(
            testContext.PostWithCsrfAsync(
                student1,
                "/api/reservations",
                new { equipmentId = 3 }),
            testContext.PostWithCsrfAsync(
                student2,
                "/api/reservations",
                new { equipmentId = 3 }));

        // Assert: solamente una reserva debe ser aceptada.
        Assert.Single(
            attempts,
            response => response.StatusCode == HttpStatusCode.Created);

        Assert.Single(
            attempts,
            response => response.StatusCode == HttpStatusCode.Conflict);

        Assert.All(attempts, response => response.Dispose());

        await using var scope = testContext.Factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

        var activeReservations = await db.Reservations.CountAsync(reservation =>
            reservation.EquipmentItemId == 3
            && (reservation.Status == ReservationStatuses.Reserved
                || reservation.Status == ReservationStatuses.CheckedOut));

        var historyEvents = await db.HistoryEvents.CountAsync(historyEvent =>
            historyEvent.Reservation.EquipmentItemId == 3);

        Assert.Equal(1, activeReservations);
        Assert.Equal(1, historyEvents);
    }

    [Fact]
    public async Task SqlServer_failed_history_insert_rolls_back_reservation_and_pickup()
    {
        // Arrange: preparar la base de datos y las cuentas.
        await using var testContext = await SqlServerApiTestContext.CreateAsync();

        await testContext.ClearReservationDataAsync();
        await testContext.DropHistoryFailureTriggerAsync();

        using var student = await testContext.SignInAsAsync(
            "student1",
            testContext.Student1Password);

        using var staff = await testContext.SignInAsAsync(
            "staff1",
            testContext.StaffPassword);

        try
        {
            // Act 1: provocar un fallo al guardar el historial de la reserva.
            await testContext.InstallHistoryFailureTriggerAsync();

            using var failedCreation = await testContext.PostWithCsrfAsync(
                student,
                "/api/reservations",
                new { equipmentId = 4 });

            // Assert 1: la operación falla y no deja datos parciales.
            Assert.Equal(
                HttpStatusCode.InternalServerError,
                failedCreation.StatusCode);

            await using (var scope = testContext.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

                Assert.Equal(0, await db.Reservations.CountAsync());
                Assert.Equal(0, await db.HistoryEvents.CountAsync());
            }

            // Act 2: retirar el trigger y crear una reserva correctamente.
            await testContext.DropHistoryFailureTriggerAsync();

            using var successfulCreation = await testContext.PostWithCsrfAsync(
                student,
                "/api/reservations",
                new { equipmentId = 4 });

            Assert.Equal(
                HttpStatusCode.Created,
                successfulCreation.StatusCode);

            var createdReservation =
                await successfulCreation.Content.ReadFromJsonAsync<JsonElement>();

            var reservationId = createdReservation.GetProperty("id").GetInt32();

            // Act 3: provocar un fallo al registrar el pickup.
            await testContext.InstallHistoryFailureTriggerAsync();

            using var failedPickup = await testContext.PostWithCsrfAsync(
                staff,
                $"/api/reservations/{reservationId}/pickup",
                new { });

            // Assert 2: el pickup falla y la reserva conserva su estado anterior.
            Assert.Equal(
                HttpStatusCode.InternalServerError,
                failedPickup.StatusCode);

            await using (var scope = testContext.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

                var reservation = await db.Reservations
                    .SingleAsync(item => item.Id == reservationId);

                var historyCount = await db.HistoryEvents.CountAsync(
                    item => item.ReservationId == reservationId);

                Assert.Equal(ReservationStatuses.Reserved, reservation.Status);
                Assert.Equal(1, historyCount);
            }
        }
        finally
        {
            // Evitar que el trigger afecte otras pruebas.
            await testContext.DropHistoryFailureTriggerAsync();
        }
    }
}
