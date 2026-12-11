const currentDate = new Date()

export const reportingToday = currentDate.toISOString().slice(0, 10)

export const reportingStart = new Date(currentDate.getTime() - 13 * 24 * 60 * 60 * 1000)
  .toISOString()
  .slice(0, 10)