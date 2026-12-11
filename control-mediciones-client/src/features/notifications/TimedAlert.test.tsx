import { MantineProvider } from '@mantine/core'
import { act, cleanup, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { TimedAlert } from './TimedAlert'

describe('TimedAlert', () => {
  afterEach(() => {
    cleanup()
    vi.useRealTimers()
  })

  it('hides an error after five seconds and restarts when its message changes', () => {
    vi.useFakeTimers()
    const { rerender } = render(<MantineProvider><TimedAlert>Error temporal</TimedAlert></MantineProvider>)

    expect(screen.getByRole('alert')).toHaveTextContent('Error temporal')
    act(() => vi.advanceTimersByTime(4999))
    expect(screen.getByRole('alert')).toBeInTheDocument()

    rerender(<MantineProvider><TimedAlert>Error actualizado</TimedAlert></MantineProvider>)
    act(() => vi.advanceTimersByTime(4999))
    expect(screen.getByRole('alert')).toBeInTheDocument()
    act(() => vi.advanceTimersByTime(1))

    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })
})