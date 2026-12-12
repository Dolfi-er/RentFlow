<script setup lang="ts">
  import { onBeforeUnmount, onMounted, ref } from 'vue'
  import LeftLines from '@/shared/components/LeftLines.vue'
  import {
    repairCategories,
    type RepairCategory,
    type RepairRequest,
    type RepairRequestDraft,
    type RepairTechnician,
  } from '../types'

  const props = defineProps<{
    request: RepairRequest | null
    technicians: RepairTechnician[]
    isSaving: boolean
    error: string
  }>()

  const emit = defineEmits<{
    create: [draft: RepairRequestDraft]
    assign: [requestId: string, technicianId: string | null]
    close: []
  }>()

  const dialog = ref<HTMLDialogElement | null>(null)
  const category = ref<RepairCategory>('plumbing')
  const description = ref('')
  const technicianId = ref(props.request?.technicianId ?? null)

  onMounted(() => dialog.value?.showModal())
  onBeforeUnmount(() => dialog.value?.close())

  function close() {
    if (!props.isSaving) emit('close')
  }

  function submitForm() {
    if (props.isSaving) return

    if (props.request) {
      emit('assign', props.request.id, technicianId.value)
    } else if (description.value) {
      emit('create', { category: category.value, description: description.value })
    }
  }
</script>

<template>
  <dialog
    ref="dialog"
    aria-labelledby="repair-dialog-title"
    class="m-auto w-150 max-w-[calc(100%-2rem)] overflow-hidden rounded-4xl bg-white backdrop:bg-black/50"
    @cancel.prevent="close"
  >
    <div class="flex">
      <LeftLines first-color="bg-[#5079B2]" second-color="bg-[#072768]" :column-width="8" />
      <form class="flex min-w-0 flex-1 flex-col gap-4 px-4 py-5" @submit.prevent="submitForm">
        <h2 id="repair-dialog-title" class="sr-only">
          {{ request ? 'Мастера' : 'Новая заявка на ремонт' }}
        </h2>
        <label v-if="request" class="flex flex-col gap-3 text-[20px]">
          Мастер
          <select
            v-model="technicianId"
            class="rounded-[20px] bg-[#F5F5F5] p-3 text-[16px]"
            :disabled="isSaving"
          >
            <option :value="null">Без мастера</option>
            <option v-for="technician in technicians" :key="technician.id" :value="technician.id">
              {{ technician.name }}
            </option>
          </select>
        </label>
        <template v-else>
          <label class="flex flex-col gap-3 text-[20px]">
            Тип ремонта
            <select
              v-model="category"
              class="rounded-[20px] bg-[#F5F5F5] p-3 text-[16px]"
              :disabled="isSaving"
            >
              <option v-for="(label, value) in repairCategories" :key="value" :value="value">
                {{ label }}
              </option>
            </select>
          </label>
          <label class="flex flex-col gap-3 text-[20px]">
            Описание
            <textarea
              v-model.trim="description"
              class="rounded-[20px] bg-[#F5F5F5] p-3 text-[16px]"
              placeholder="Опишите, что нужно починить"
              rows="3"
              :disabled="isSaving"
              required
            ></textarea>
          </label>
        </template>
        <p v-if="error" class="text-red-800" role="alert">{{ error }}</p>
        <div class="mt-8 flex flex-wrap justify-between gap-3 text-white">
          <button
            type="button"
            class="w-35 cursor-pointer rounded-[20px] bg-[#996F51] py-3 disabled:opacity-50"
            :disabled="isSaving"
            @click="close"
          >
            Отмена
          </button>
          <button
            type="submit"
            class="w-35 cursor-pointer rounded-[20px] bg-[#351303] py-3 disabled:opacity-50"
            :disabled="isSaving || (!request && !description)"
          >
            Сохранить
          </button>
        </div>
      </form>
    </div>
  </dialog>
</template>
