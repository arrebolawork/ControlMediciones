import { createContext } from 'react'

export type FeedbackType = 'success' | 'error' | 'info'

export type Notify = (message: string, type?: FeedbackType) => void

export interface FeedbackMessage {
  id: string
  message: string
  type: FeedbackType
}

export const FeedbackContext = createContext<Notify>(() => undefined)