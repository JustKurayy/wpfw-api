import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { getSession, login, register } from './api/auth'
import { ErrorMessage } from './Feedback'

export default function AuthPage({ registering = false, onLogin }) {
  const navigate = useNavigate()
  const [pending, setPending] = useState(false)
  const [error, setError] = useState(null)
  const title = registering ? 'Registreren' : 'Inloggen'

  async function submit(event) {
    event.preventDefault()
    const form = event.currentTarget
    const credentials = Object.fromEntries(new FormData(form))
    setError(null)
    setPending(true)

    try {
      if (registering) {
        await register(credentials)
        navigate('/inloggen', {
          state: { notice: 'Je account is aangemaakt als Gast. Je kunt nu inloggen.' },
        })
      } else {
        await login(credentials)
        const session = await getSession()
        if (!session) throw new Error('De browser heeft de sessiecookie niet opgeslagen. Open de website via HTTPS.')
        onLogin(session)
        navigate('/projecten', { state: { notice: 'Je bent ingelogd.' } })
      }
    } catch (failure) {
      setError(!registering && failure.status === 401
        ? new Error('Inloggen mislukt. Controleer je e-mailadres en wachtwoord.')
        : failure)
    } finally {
      setPending(false)
    }
  }

  return (
    <>
      <h1>{title}</h1>
      <ErrorMessage error={error} />
      <form onSubmit={submit}>
        <fieldset disabled={pending}>
          <label>
            E-mailadres
            <input name="email" type="email" autoComplete="email" required maxLength={256} />
          </label>
          <label>
            Wachtwoord
            <input name="password" type="password" required maxLength={128}
              autoComplete={registering ? 'new-password' : 'current-password'}
              minLength={registering ? 12 : undefined}
              aria-describedby={registering ? 'password-help' : undefined} />
          </label>
          {registering && (
            <small id="password-help">Minimaal 12 tekens, met een hoofdletter, kleine letter, cijfer en speciaal teken.</small>
          )}
          <button>{pending ? 'Bezig…' : title}</button>
        </fieldset>
      </form>
      <p>{registering ? <Link to="/inloggen">Naar inloggen</Link> : <Link to="/registreren">Account aanmaken</Link>}</p>
    </>
  )
}
