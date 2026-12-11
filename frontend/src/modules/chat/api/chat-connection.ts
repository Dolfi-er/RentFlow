import { HttpTransportType, HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import api from '@/services/axios'
import { useUserStore } from '@/shared/stores'
import type { TChatMessageEvent, TMessage } from '../types'

export function createChatConnection(onMessage: (chatId: string, message: TMessage) => void) {
  const user = useUserStore()
  const mockEnabled = import.meta.env.VITE_API_MOCKING === 'true'
  const hubUrl = api.getUri({ url: 'chats/chatHub' })
  const connection = new HubConnectionBuilder()
    .withUrl(hubUrl, {
      accessTokenFactory: () => (mockEnabled ? '' : user.token),
      transport: HttpTransportType.WebSockets,
      skipNegotiation: true,
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()

  connection.on('ReceiveMessage', (event: TChatMessageEvent) => {
    onMessage(event.chatId, {
      id: event.id,
      datetime: event.sendDate,
      message: event.text,
      sender: true,
    })
  })

  return connection
}
