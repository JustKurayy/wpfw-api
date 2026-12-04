import { useState } from 'react'
import { ErrorMessage } from './Feedback'

export default function ContentForm({ fields, item, onSave, onCancel }) {
  const [error, setError] = useState(null)
  const [pending, setPending] = useState(false)

  async function submit(event) {
    event.preventDefault()
    const values = Object.fromEntries(new FormData(event.currentTarget))
    setError(null)
    setPending(true)

    try {
      await onSave(values)
    } catch (failure) {
      setError(failure)
    } finally {
      setPending(false)
    }
  }

  return (
    <form onSubmit={submit}>
      <ErrorMessage error={error} />
      <fieldset disabled={pending}>
        {fields.map(({ name, label, type, minLength, maxLength }) => {
          const value = item?.[name] ?? ''
          const attributes = { name, minLength, maxLength, required: true }
          return (
            <label key={name}>
              {label}
              {type === 'textarea'
                ? <textarea {...attributes} defaultValue={value} rows={6} />
                : <input {...attributes} type={type ?? 'text'}
                    defaultValue={type === 'date' ? value.slice(0, 10) : value} />}
            </label>
          )
        })}
        <div className="actions">
          <button>{pending ? 'Opslaan…' : 'Opslaan'}</button>
          <button type="button" className="secondary" onClick={onCancel}>Annuleren</button>
        </div>
      </fieldset>
    </form>
  )
}
