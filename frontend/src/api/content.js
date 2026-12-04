import { request } from './request'

export const getItems = (collection, signal) => request(`/${collection}`, { signal })
export const getItem = (collection, id, signal) => request(`/${collection}/${id}`, { signal })
export const createItem = (collection, body) => request(`/${collection}`, { method: 'POST', body })
export const updateItem = (collection, id, body) => request(`/${collection}/${id}`, { method: 'PUT', body })
export const deleteItem = (collection, id) => request(`/${collection}/${id}`, { method: 'DELETE' })
