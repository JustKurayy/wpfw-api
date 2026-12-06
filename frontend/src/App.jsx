import { useEffect, useState } from 'react'
import { Link, Navigate, NavLink, Route, Routes, useLocation, useNavigate } from 'react-router'
import AuthPage from './AuthPage'
import { getSession, logout } from './api/auth'
import { ContentDetailRoute, ContentList, sections } from './ContentPages'
import { ErrorMessage } from './Feedback'

export default function App() {
  const [session, setSession] = useState(undefined)
  const [sessionError, setSessionError] = useState(null)
  const [signingOut, setSigningOut] = useState(false)
  const location = useLocation()
  const navigate = useNavigate()
  const canWrite = session?.roles.some((role) => role === 'Editor' || role === 'Admin')

  useEffect(() => {
    const controller = new AbortController()

    getSession(controller.signal).then((user) => {
      if (!controller.signal.aborted) setSession(user)
    }).catch((failure) => {
      if (!controller.signal.aborted) {
        setSession(null)
        setSessionError(failure)
      }
    })

    return () => controller.abort()
  }, [])

  async function signOut() {
    setSigningOut(true)
    setSessionError(null)

    try {
      await logout()
      setSession(null)
      navigate('/projecten', { state: { notice: 'Je bent uitgelogd.' } })
    } catch (failure) {
      if (failure.status === 401) setSession(null)
      setSessionError(failure)
    } finally {
      setSigningOut(false)
    }
  }

  function signedIn(user) {
    setSession(user)
    setSessionError(null)
  }

  return (
    <>
      <header>
        <div className="header-inner">
          <Link className="brand" to="/">WPFW Portfolio</Link>
          <nav aria-label="Hoofdnavigatie">
            {sections.map((section) => <NavLink key={section.path} to={section.path}>{section.title}</NavLink>)}
          </nav>
          <div className="account">
            {session === undefined && <span role="status">Sessie controleren…</span>}
            {session === null && <NavLink to="/inloggen">Inloggen</NavLink>}
            {session && (
              <>
                <span>{session.email} ({session.roles.join(', ')})</span>
                <button className="secondary" disabled={signingOut} onClick={signOut}>
                  {signingOut ? 'Uitloggen…' : 'Uitloggen'}
                </button>
              </>
            )}
          </div>
        </div>
      </header>
      <main>
        <ErrorMessage error={sessionError} />
        {location.state?.notice && <p className="notice" role="status">{location.state.notice}</p>}
        <Routes>
          <Route path="/" element={<Navigate to="/projecten" replace />} />
          {sections.map((section) => (
            <Route key={section.path} path={section.path}>
              <Route index element={<ContentList key={section.path} section={section} canWrite={canWrite} />} />
              <Route path=":id" element={<ContentDetailRoute section={section} canWrite={canWrite} />} />
            </Route>
          ))}
          <Route path="/inloggen" element={session === undefined ? null
            : session ? <Navigate to="/projecten" replace /> : <AuthPage key="login" onLogin={signedIn} />} />
          <Route path="/registreren" element={session === undefined ? null
            : session ? <Navigate to="/projecten" replace /> : <AuthPage key="register" registering />} />
          <Route path="*" element={<><h1>Pagina niet gevonden</h1><Link to="/">Naar het overzicht</Link></>} />
        </Routes>
      </main>
      <footer className="site-footer">
        <p>WPFW Portfolio op Azure</p>
      </footer>
    </>
  )
}
