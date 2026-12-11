import { Alert, type AlertProps } from '@mantine/core'
import { useEffect, useState, type ReactNode } from 'react'

type TimedAlertProps = Omit<AlertProps, 'children' | 'onClose' | 'withCloseButton'> & {
  children: ReactNode
  duration?: number
  resetKey?: number | string
}

export function TimedAlert({ children, duration = 5000, resetKey, ...props }: TimedAlertProps) {
  const [dismissedKey, setDismissedKey] = useState<number | string | null>(null)
  const alertKey = resetKey ?? (typeof children === 'string' ? children : '')

  useEffect(() => {
    const timer = window.setTimeout(() => setDismissedKey(alertKey), duration)
    return () => window.clearTimeout(timer)
  }, [alertKey, duration])

  if (dismissedKey === alertKey) {
    return null
  }

  return (
    <Alert {...props} color={props.color ?? 'red'} role={props.role ?? 'alert'} withCloseButton onClose={() => setDismissedKey(alertKey)}>
      {children}
    </Alert>
  )
}