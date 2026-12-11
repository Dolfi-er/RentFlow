<script setup lang="ts">
  import LeftLines from '@/shared/components/LeftLines.vue'
  import ChatList from './ChatList.vue'
  import Chat from './TheChat.vue'
  import { computed, provide, ref, watch } from 'vue'
  import type { TChat, TMessage } from '../types/index.ts'
  import { fetchChats } from '../api/index.ts'
  import { createChatConnection } from '../api/chat-connection'
  import { useRoute } from 'vue-router'

  const chats = ref<TChat[]>([])

  const activeChat = computed(() => {
    return chats.value.find((chat) => chat.id === activeChatId.value)
  })
  const activeChatId = ref<string | undefined>()

  const chooseChat = (id: string) => {
    activeChatId.value = id
  }
  provide('chooseChat', chooseChat)

  function storeMessage(chatId: string, message: TMessage) {
    const chat = chats.value.find((chat) => chat.id === chatId)
    if (!chat || chat.messages.some(({ id }) => id === message.id)) return

    const timestamp = Date.parse(message.datetime)
    const index = chat.messages.findIndex(({ datetime }) => Date.parse(datetime) <= timestamp)
    chat.messages.splice(index === -1 ? chat.messages.length : index, 0, message)
  }

  provide('addMessage', (chatId: string, messageId: string, message: string) => {
    storeMessage(chatId, {
      id: messageId,
      datetime: new Date().toISOString(),
      message,
      sender: false,
    })
  })

  const route = useRoute()
  watch(
    () => route.params.id,
    async (facilityId, _, onCleanup) => {
      chats.value = []
      activeChatId.value = undefined
      if (typeof facilityId !== 'string') return

      let disposed = false
      let loadingHistory = true
      const pendingMessages: { chatId: string; message: TMessage }[] = []
      const connection = createChatConnection((chatId, message) => {
        if (disposed) return
        if (loadingHistory) {
          pendingMessages.push({ chatId, message })
        } else {
          storeMessage(chatId, message)
        }
      })

      onCleanup(() => {
        disposed = true
        void connection.stop()
      })

      void connection.start().catch((err) => {
        if (!disposed) console.error('Не удалось подключиться к чату', err)
      })

      try {
        const facilityChats = await fetchChats(facilityId)
        if (disposed) return
        chats.value = facilityChats
        pendingMessages.forEach(({ chatId, message }) => storeMessage(chatId, message))
        activeChatId.value = chats.value[0]?.id
      } catch (err) {
        if (!disposed) console.error('Не удалось загрузить список чатов', err)
      } finally {
        loadingHistory = false
        pendingMessages.length = 0
      }
    },
    { immediate: true },
  )
</script>

<template>
  <section class="bg-white rounded-4xl h-screen overflow-hidden flex gap-2">
    <LeftLines first-color="bg-[#072768]" second-color="bg-[#5079B2]" />
    <div class="flex-1 flex pb-3">
      <ChatList :chats="chats" />
      <Chat
        v-if="activeChat"
        :key="activeChat.id"
        :id="activeChat.id"
        :user="activeChat.user"
        :messages="activeChat.messages"
      />
      <p class="text-[18px] flex-1 self-center text-center" v-else>Список чатов пуст</p>
    </div>
  </section>
</template>
