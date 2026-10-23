export type TChatResponse = {
  id: string
  name: string | null
}

export type TChatInfoResponse = {
  chatId: string
  user: string | null
  messages: {
    messageId: string
    dateTime: string
    isSender: boolean
    message: string
  }[]
}
