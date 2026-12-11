import { ws } from 'msw/ws'
import type { TChatMessageEvent } from '@/modules/chat/types'
import { mockChats } from './mock-data'

const chatHub = ws.link('ws://localhost:5054/chats/chatHub')
const recordSeparator = '\u001e'
const mockMessageIntervalMs = 2000
const mockMessages = [
  'Здравствуйте! Хотела уточнить детали просмотра.',
  'Мы сможем приехать завтра к 18:30.',
  'Подскажите, пожалуйста, номер подъезда.',
  'И где удобнее припарковаться рядом с домом?',
  'Спасибо! До встречи.',
]

export const chatWebSocketHandler = chatHub.addEventListener('connection', ({ client }) => {
  const chat = mockChats[0]
  if (!chat) return

  const send = (frame: object) => client.send(JSON.stringify(frame) + recordSeparator)
  let interval: ReturnType<typeof setInterval> | undefined

  client.addEventListener('message', ({ data }) => {
    if (typeof data !== 'string') return

    for (const record of data.split(recordSeparator).filter(Boolean)) {
      const frame = JSON.parse(record)
      if (frame.type === 6) send({ type: 6 })
      if (frame.protocol !== 'json' || frame.version !== 1 || interval !== undefined) continue

      send({})
      let index = 0
      interval = setInterval(() => {
        const text = mockMessages[index++]
        if (index === mockMessages.length) clearInterval(interval)
        if (text === undefined) {
          return
        }

        const message: TChatMessageEvent = {
          id: crypto.randomUUID(),
          chatId: chat.chatId,
          text,
          senderId: '51e5dbe3-3a4b-46c5-862f-0860f151c710',
          sendDate: new Date().toISOString(),
        }
        send({ type: 1, target: 'ReceiveMessage', arguments: [message] })
      }, mockMessageIntervalMs)
    }
  })

  client.addEventListener('close', () => clearInterval(interval), { once: true })
})
