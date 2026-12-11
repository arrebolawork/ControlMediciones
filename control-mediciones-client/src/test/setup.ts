import '@testing-library/jest-dom/vitest'

Object.defineProperty(globalThis, 'ResizeObserver', {
  writable: true,
  value: class ResizeObserverStub {
    observe() {}
    unobserve() {}
    disconnect() {}
  },
})