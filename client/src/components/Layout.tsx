
import { Outlet } from 'react-router'
import Navbar from './Navbar'
import type { CurrentUser } from '../types/reservation'

interface LayoutProps {
  user: CurrentUser | null
  onSignOut: () => void
}

function Layout({ user, onSignOut }: LayoutProps) {
  return (
    <div className="app">
      <Navbar user={user} onSignOut={onSignOut} />

      <main>
        <Outlet />
      </main>

      <footer>
        <p>CELD · Campus Equipment Lending Desk</p>
        <p>Developed by Santiago Rivera, Dana Paradis and Adriana Onna</p>
        <p><a href="/images/ATTRIBUTIONS.txt">Photo credits</a></p>
      </footer>
    </div>
  )
}

export default Layout
