import { MantineProvider } from '@mantine/core'
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { FeedbackProvider } from './FeedbackProvider'
import { useFeedback } from './useFeedback'

describe('FeedbackProvider', () => {
  afterEach(() => {
    cleanup()
    vi.useRealTimers()
  })

  it('keeps global error feedback for five seconds', () => {
    vi.useFakeTimers()

    render(
      <MantineProvider>
        <FeedbackProvider>
          <FeedbackTrigger />
        </FeedbackProvider>
      </MantineProvider>,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Mostrar error' }))
    expect(screen.getByRole('alert')).toHaveTextContent('Error global')
    act(() => vi.advanceTimersByTime(4999))
    expect(screen.getByRole('alert')).toBeInTheDocument()
    act(() => vi.advanceTimersByTime(1))

    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })
})

function FeedbackTrigger() {
  const notify = useFeedback()
  return <button onClick={() => notify('Error global', 'error')}>Mostrar error</button>
}