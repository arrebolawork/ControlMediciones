import { Alert } from '@mantine/core'
import { useCallback, useState, type ReactNode } from 'react'
import { FeedbackContext, type FeedbackMessage, type Notify } from './FeedbackContext'

export function FeedbackProvider({ children }: { children: ReactNode }) {
  const [messages, setMessages] = useState<FeedbackMessage[]>([])
  const notify = useCallback<Notify>((message, type = 'info') => {
    const id = `${Date.now()}-${Math.random()}`
    setMessages(current => [...current, { id, message, type }].slice(-4))
    window.setTimeout(() => setMessages(current => current.filter(item => item.id !== id)), 4500)
  }, [])

  return (
    <FeedbackContext.Provider value={notify}>
      {children}
      <div className="toast-region" aria-live="polite" aria-relevant="additions">
        {messages.map(item => (
          <Alert key={item.id} color={item.type === 'success' ? 'teal' : item.type === 'error' ? 'red' : 'blue'}
            role={item.type === 'error' ? 'alert' : 'status'} withCloseButton
            onClose={() => setMessages(current => current.filter(message => message.id !== item.id))}>
            {item.message}
          </Alert>
        ))}
      </div>
    </FeedbackContext.Provider>
  )
}