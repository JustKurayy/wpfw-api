import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { createItem, deleteItem, getItem, getItems, updateItem } from './api/content'
import ContentForm from './ContentForm'
import { ErrorMessage } from './Feedback'

const titleField = { name: 'titel', label: 'Titel', minLength: 2, maxLength: 200 }

export const sections = [
  {
    path: '/projecten',
    collection: 'projects',
    title: 'Projecten',
    singular: 'Project',
    date: 'datum',
    fields: [
      titleField,
      { name: 'beschrijving', label: 'Beschrijving', type: 'textarea', minLength: 10, maxLength: 2000 },
      { name: 'categorie', label: 'Categorie', minLength: 2, maxLength: 100 },
      { name: 'gitHubUrl', label: 'GitHub-URL', type: 'url', maxLength: 2048 },
      { name: 'datum', label: 'Datum', type: 'date' },
    ],
  },
  {
    path: '/blogposts',
    collection: 'blogposts',
    title: 'Blogposts',
    singular: 'Blogpost',
    date: 'publicatiedatum',
    fields: [
      titleField,
      { name: 'inhoud', label: 'Inhoud', type: 'textarea', minLength: 10, maxLength: 20000 },
      { name: 'publicatiedatum', label: 'Publicatiedatum', type: 'date' },
    ],
  },
]

function useContent(collection, id) {
  const [data, setData] = useState(null)
  const [error, setError] = useState(null)

  useEffect(() => {
    const controller = new AbortController()
    const request = id === undefined
      ? getItems(collection, controller.signal)
      : getItem(collection, id, controller.signal)

    request.then((result) => {
      if (!controller.signal.aborted) setData(result)
    }).catch((failure) => {
      if (!controller.signal.aborted) setError(failure)
    })

    return () => controller.abort()
  }, [collection, id])

  return { data, error, setData }
}

function ItemDate({ value }) {
  return <time dateTime={value.slice(0, 10)}>{value.slice(0, 10).split('-').reverse().join('-')}</time>
}

export function ContentList({ section, canWrite }) {
  const { data: items, error } = useContent(section.collection)
  const [creating, setCreating] = useState(false)
  const navigate = useNavigate()

  async function add(values) {
    const item = await createItem(section.collection, values)
    navigate(`${section.path}/${item.id}`, { state: { notice: `${section.singular} toegevoegd.` } })
  }

  return (
    <>
      <h1>{section.title}</h1>
      {canWrite && (creating
        ? <section><h2>{section.singular} toevoegen</h2>
            <ContentForm fields={section.fields} onSave={add} onCancel={() => setCreating(false)} />
          </section>
        : <button onClick={() => setCreating(true)}>{section.singular} toevoegen</button>)}
      <ErrorMessage error={error} />
      {!error && items === null && <p role="status">Laden…</p>}
      {items?.length === 0 && <p>Er zijn nog geen {section.title.toLowerCase()}.</p>}
      {items?.length > 0 && (
        <ul className="item-list">
          {items.map((item) => (
            <li key={item.id}>
              <Link to={`${section.path}/${item.id}`}>{item.titel}</Link>
              <p className="muted">{item.categorie && <>{item.categorie} · </>}<ItemDate value={item[section.date]} /></p>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}

export function ContentDetailRoute({ section, canWrite }) {
  const { id } = useParams()
  if (!/^\d+$/.test(id)) {
    return <><Link to={section.path}>Terug naar {section.title.toLowerCase()}</Link><p role="alert">Dit item bestaat niet.</p></>
  }

  return <ContentDetail key={`${section.collection}/${id}`} section={section} id={id} canWrite={canWrite} />
}

function ContentDetail({ section, id, canWrite }) {
  const { data: item, error, setData } = useContent(section.collection, id)
  const [editing, setEditing] = useState(false)
  const [deleting, setDeleting] = useState(false)
  const [deleteError, setDeleteError] = useState(null)
  const [notice, setNotice] = useState('')
  const navigate = useNavigate()

  async function save(values) {
    const updated = await updateItem(section.collection, id, values)
    setData(updated)
    setEditing(false)
    setNotice(`${section.singular} bijgewerkt.`)
  }

  async function remove() {
    if (!window.confirm(`Wil je ‘${item.titel}’ verwijderen?`)) return

    setDeleting(true)
    setDeleteError(null)
    try {
      await deleteItem(section.collection, id)
      navigate(section.path, { state: { notice: `${section.singular} verwijderd.` } })
    } catch (failure) {
      setDeleteError(failure)
    } finally {
      setDeleting(false)
    }
  }

  return (
    <>
      <Link to={section.path}>Terug naar {section.title.toLowerCase()}</Link>
      <ErrorMessage error={error} />
      {!error && !item && <p role="status">Laden…</p>}
      {item && (
        <article>
          <h1>{item.titel}</h1>
          <p className="muted">{item.categorie && <>{item.categorie} · </>}<ItemDate value={item[section.date]} /></p>
          <p className="content-text">{item.beschrijving ?? item.inhoud}</p>
          {/^https?:\/\//i.test(item.gitHubUrl) && <p><a href={item.gitHubUrl}>Bekijk op GitHub</a></p>}
          {notice && <p role="status">{notice}</p>}
          <ErrorMessage error={deleteError} />
          {canWrite && (editing
            ? <section>
                <h2>{section.singular} bewerken</h2>
                <ContentForm fields={section.fields} item={item} onSave={save} onCancel={() => setEditing(false)} />
              </section>
            : <div className="actions">
                <button disabled={deleting} onClick={() => { setEditing(true); setNotice('') }}>Bewerken</button>
                <button disabled={deleting} className="danger" onClick={remove}>
                  {deleting ? 'Verwijderen…' : 'Verwijderen'}
                </button>
              </div>)}
        </article>
      )}
    </>
  )
}
