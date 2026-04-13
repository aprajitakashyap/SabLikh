export type User = {
  id: string
  email: string
}

export type AccessTokenResponse = {
  accessToken: string
  expiresIn: number
  user: User
}

export type RegisterResponse = {
  id: string
  email: string
  createdAt: string
}

export type NoteSummary = {
  id: string
  title: string
  excerpt: string
  tags: string[]
  createdAt: string
  updatedAt: string
}

export type NoteDetail = {
  id: string
  title: string
  content: string
  tags: string[]
  createdAt: string
  updatedAt: string
}

export type NoteWriteResponse = {
  id: string
  title: string
  updatedAt: string
}

export type Tag = {
  id: string
  name: string
  noteCount: number
}

export type PagedResult<T> = {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}
