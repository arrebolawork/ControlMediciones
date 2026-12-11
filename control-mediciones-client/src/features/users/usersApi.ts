import { apiRequest } from '../../lib/api'

export interface UserSummary {
  id: string
  email: string
  displayName: string
  roles: string[]
}

export type ManagedUserRole = 'Supervisor' | 'Técnico' | 'Consulta'

export interface CreateUserInput {
  email: string
  displayName: string
  password: string
  role: ManagedUserRole
}

export const usersApi = {
  list() {
    return apiRequest<UserSummary[]>('/api/users')
  },

  create(input: CreateUserInput) {
    return apiRequest<UserSummary>('/api/users', { method: 'POST', body: JSON.stringify(input) })
  },
}