<script setup lang="ts">
  import { ref, watch } from 'vue'
  import LeftLines from '@/shared/components/LeftLines.vue'
  import { createRepairRequest, fetchRepairRequests, updateRepairRequest } from '../api'
  import type { RepairRequest, RepairRequestDraft, RepairStatus, RepairTechnician } from '../types'
  import RepairRequestList from './RepairRequestList.vue'
  import RepairRequestModal from './RepairRequestModal.vue'

  const props = defineProps<{ id: string }>()
  const requests = ref<RepairRequest[]>([])
  const technicians = ref<RepairTechnician[]>([])
  const isLoading = ref(true)
  const isSaving = ref(false)
  const loadError = ref('')
  const saveError = ref('')
  const dialogError = ref('')

  const modalRequest = ref<RepairRequest | null>()

  let loadController: AbortController
  watch(
    () => props.id,
    async (id, _, onCleanup) => {
      const controller = new AbortController()
      loadController = controller
      onCleanup(() => controller.abort())
      closeModal()
      requests.value = []
      technicians.value = []
      loadError.value = ''
      saveError.value = ''
      isLoading.value = true

      try {
        const data = await fetchRepairRequests(id, controller.signal)
        if (controller.signal.aborted) return
        requests.value = data.requests
        technicians.value = data.technicians
      } catch {
        if (!controller.signal.aborted) loadError.value = 'Не удалось загрузить заявки на ремонт'
      } finally {
        if (!controller.signal.aborted) isLoading.value = false
      }
    },
    { immediate: true },
  )

  function openModal(request: RepairRequest | null = null) {
    dialogError.value = ''
    modalRequest.value = request
  }

  function closeModal() {
    modalRequest.value = undefined
  }

  async function save(operation: () => Promise<RepairRequest>, inDialog = false) {
    if (isSaving.value) return

    const { signal } = loadController
    isSaving.value = true
    const error = inDialog ? dialogError : saveError
    error.value = ''

    try {
      const saved = await operation()
      if (signal.aborted) return

      const index = requests.value.findIndex(({ id }) => id === saved.id)
      if (index === -1) requests.value.push(saved)
      else requests.value[index] = saved
      if (inDialog) closeModal()
    } catch {
      if (!signal.aborted) error.value = 'Не удалось сохранить заявку. Попробуйте ещё раз.'
    } finally {
      isSaving.value = false
    }
  }

  function addRequest(draft: RepairRequestDraft) {
    return save(() => createRepairRequest(props.id, draft), true)
  }

  function assignTechnician(requestId: string, technicianId: string | null) {
    return save(() => updateRepairRequest(props.id, requestId, { technicianId }), true)
  }

  function changeStatus(request: RepairRequest, status: RepairStatus) {
    if (request.status !== status) {
      return save(() => updateRepairRequest(props.id, request.id, { status }))
    }
  }
</script>

<template>
  <section class="flex gap-2 overflow-hidden rounded-4xl bg-white" aria-label="Заявки на ремонт">
    <LeftLines first-color="bg-[#5079B2]" second-color="bg-[#072768]" />
    <div class="min-w-0 flex-1">
      <div
        v-if="isLoading || loadError || requests.length === 0"
        class="flex h-30 items-center justify-center px-3 text-center text-[18px]"
      >
        <p v-if="isLoading" role="status">Загрузка заявок…</p>
        <p v-else-if="loadError" class="text-red-800" role="alert">{{ loadError }}</p>
        <p v-else>Заявок на ремонт пока нет</p>
      </div>
      <RepairRequestList
        v-else
        :requests="requests"
        :technicians="technicians"
        :disabled="isSaving"
        @status="changeStatus"
        @technicians="openModal"
      />
      <p v-if="saveError" class="px-3 pb-3 text-red-800" role="alert">{{ saveError }}</p>
    </div>
    <button
      type="button"
      aria-label="Добавить заявку на ремонт"
      title="Добавить заявку на ремонт"
      :disabled="isLoading || isSaving || !!loadError"
      class="fixed right-15 bottom-15 flex size-15 cursor-pointer items-center justify-center rounded-full bg-[#072768] disabled:cursor-default disabled:opacity-50"
      @click="openModal()"
    >
      <img src="@/assets/svg/docs/docs.svg" alt="" />
    </button>
    <RepairRequestModal
      v-if="modalRequest !== undefined"
      :request="modalRequest"
      :technicians="technicians"
      :is-saving="isSaving"
      :error="dialogError"
      @create="addRequest"
      @assign="assignTechnician"
      @close="closeModal"
    />
  </section>
</template>
