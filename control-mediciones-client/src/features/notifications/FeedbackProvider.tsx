import { Alert } from '@mantine/core'
import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { FeedbackContext, type FeedbackMessage, type Notify } from './FeedbackContext'

export function FeedbackProvider({ children }: { children: ReactNode }) {
  const [messages, setMessages] = useState<FeedbackMessage[]>([])
  const timers = useRef(new Map<string, number>())
  const dismiss = useCallback((id: string) => {
    const timer = timers.current.get(id)
    if (timer !== undefined) {
      window.clearTimeout(timer)
      timers.current.delete(id)
    }
    setMessages(current => current.filter(item => item.id !== id))
  }, [])

  useEffect(() => () => {
    timers.current.forEach(timer => window.clearTimeout(timer))
    timers.current.clear()
  }, [])

  const notify = useCallback<Notify>((message, type = 'info') => {
    const id = `${Date.now()}-${Math.random()}`
    setMessages(current => [...current, { id, message, type }].slice(-4))
    timers.current.set(id, window.setTimeout(() => dismiss(id), 5000))
  }, [dismiss])

  return (
    <FeedbackContext.Provider value={notify}>
      {children}
      <div className="toast-region" aria-live="polite" aria-relevant="additions">
        {messages.map(item => (
          <Alert key={item.id} color={item.type === 'success' ? 'teal' : item.type === 'error' ? 'red' : 'blue'}
            role={item.type === 'error' ? 'alert' : 'status'} withCloseButton
            onClose={() => dismiss(item.id)}>
            {item.message}
          </Alert>
        ))}
      </div>
    </FeedbackContext.Provider>
  )
}