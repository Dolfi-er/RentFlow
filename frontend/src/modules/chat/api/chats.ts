import api from '@/services/axios'
import type { TChat, TChatInfoResponse, TChatResponse } from '../types'

export async function fetchChats(facilityId: string): Promise<TChat[]> {
  const { data } = await api.get<{ value: TChatResponse[] }>(`chats/dialogue/all/${facilityId}`)

  return Promise.all(
    data.value.map(async (chat): Promise<TChat> => {
      const { data: chatInfo } = await api.get<{ value: TChatInfoResponse }>(
        `chats/dialogue/${chat.id}`,
      )
      return {
        id: chatInfo.value.chatId,
        user: chatInfo.value.user || 'Аноним',
        messages: chatInfo.value.messages
          .map((message) => ({
            id: message.messageId,
            datetime: message.dateTime,
            sender: !message.isSender,
            message: message.message,
          }))
          .sort((a, b) => new Date(b.datetime).getTime() - new Date(a.datetime).getTime()),
      }
    }),
  )
}

export async function sendMessage(chatId: string, message: string): Promise<string> {
  const formData = new FormData()

  formData.append('statusId', '35fbeb05-a68a-4b9e-9cf1-014e711e1ae4')
  formData.append('chatId', chatId)
  formData.append('text', message)

  const { data: messageId } = await api.post<string>(`chats/messages`, formData, {
    headers: {
      'Content-Type': 'multipart/form-data',
    },
  })
  return messageId
}
