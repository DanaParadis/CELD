interface PaginationProps {
  page: number
  pageCount: number
  onPageChange: (page: number) => void
}

function Pagination({ page, pageCount, onPageChange }: PaginationProps) {
  if (pageCount <= 1) return null

  const goToPage = (nextPage: number) => {
    onPageChange(Math.min(pageCount, Math.max(1, nextPage)))
  }

  return (
    <nav className="pagination" aria-label="Pagination">
      <button
        type="button"
        onClick={() => goToPage(1)}
        disabled={page === 1}
        aria-label="First page"
      >
        &lt;&lt;
      </button>
      <button
        type="button"
        onClick={() => goToPage(page - 1)}
        disabled={page === 1}
        aria-label="Previous page"
      >
        &lt;
      </button>

      {Array.from({ length: pageCount }, (_, index) => index + 1).map(
        (pageNumber) => (
          <button
            type="button"
            key={pageNumber}
            className={pageNumber === page ? 'active' : ''}
            onClick={() => goToPage(pageNumber)}
            aria-current={pageNumber === page ? 'page' : undefined}
            aria-label={`Page ${pageNumber}`}
          >
            {pageNumber}
          </button>
        ),
      )}

      <button
        type="button"
        onClick={() => goToPage(page + 1)}
        disabled={page === pageCount}
        aria-label="Next page"
      >
        &gt;
      </button>
      <button
        type="button"
        onClick={() => goToPage(pageCount)}
        disabled={page === pageCount}
        aria-label="Last page"
      >
        &gt;&gt;
      </button>
    </nav>
  )
}

export default Pagination
