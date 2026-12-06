export async function request(path, { method = 'GET', body, signal } = {}) {
  const hasBody = body !== undefined
  const headers = new Headers()
  if (hasBody) headers.set('Content-Type', 'application/json')
  if (method !== 'GET') {
    const { token } = await request('/security/csrf', { signal })
    headers.set('X-CSRF-TOKEN', token)
  }

  let response

  try {
    response = await fetch(`/api${path}`, {
      method,
      signal,
      credentials: 'same-origin',
      headers,
      body: hasBody ? JSON.stringify(body) : undefined,
    })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error('De API is onbereikbaar. Controleer of de backend draait.')
  }

  const isJson = response.headers.get('content-type')?.includes('json')

  if (!response.ok) {
    const problem = isJson ? await response.json() : null
    const messages = {
      400: 'Controleer je invoer.',
      401: 'Meld je aan om deze actie uit te voeren.',
      403: 'Voor deze actie is de rol Editor of Admin nodig.',
      404: 'Dit item bestaat niet.',
    }
    const error = new Error(messages[response.status] ?? 'De API-aanvraag is mislukt.')
    error.status = response.status
    error.details = Object.values(problem?.errors ?? {}).flat()
    throw error
  }

  return isJson ? response.json() : undefined
}
