<script setup lang="ts">
  import plumbingIcon from '@/assets/svg/repair-requests/water-supply.svg'
  import electricalIcon from '@/assets/svg/repair-requests/electricity.svg'
  import coolingIcon from '@/assets/svg/repair-requests/conditioner.svg'
  import requestIcon from '@/assets/svg/repair-requests/request.svg'
  import { repairCategories, repairStatuses, type RepairRequest, type RepairStatus } from '../types'

  const props = defineProps<{
    request: RepairRequest
    technicianName?: string
    disabled: boolean
  }>()

  const emit = defineEmits<{
    status: [status: RepairStatus]
    technicians: []
  }>()

  const icons = {
    plumbing: plumbingIcon,
    electrical: electricalIcon,
    cooling: coolingIcon,
    other: requestIcon,
  }

  function changeStatus(event: Event) {
    const select = event.target as HTMLSelectElement
    const status = select.value as RepairStatus
    select.value = props.request.status
    emit('status', status)
  }
</script>

<template>
  <li
    class="grid min-h-24 grid-cols-2 items-stretch gap-y-3 border-b pb-2 font-normal last:border-none @2xl:grid-cols-[auto_minmax(9rem,2fr)_minmax(0,3fr)_minmax(7rem,1fr)_minmax(7rem,1fr)] @2xl:gap-y-0"
  >
    <div class="col-span-2 flex items-center gap-3 @2xl:col-span-1 @2xl:mr-3">
      <span class="flex size-10 shrink-0 items-center justify-center rounded-full bg-[#5079B2]">
        <img :src="icons[request.category]" alt="" class="size-7 brightness-0 invert" />
      </span>
      <span class="text-[17px] @2xl:hidden">{{ repairCategories[request.category] }}</span>
    </div>
    <p class="hidden items-center justify-center border-x px-2 text-center text-[17px] @2xl:flex">
      {{ repairCategories[request.category] }}
    </p>
    <p
      class="col-span-2 flex items-center wrap-anywhere text-[16px] @2xl:col-span-1 @2xl:justify-center @2xl:border-r @2xl:px-2 @2xl:text-center"
    >
      {{ request.description }}
    </p>
    <div class="flex flex-col justify-center gap-1 pr-3 @2xl:border-r @2xl:px-2">
      <select
        :aria-label="`Статус заявки «${request.description}»`"
        :value="request.status"
        :disabled="disabled"
        class="w-full cursor-pointer rounded-sm bg-white py-2 disabled:cursor-default"
        @change="changeStatus"
      >
        <option v-for="(label, status) in repairStatuses" :key="status" :value="status">
          {{ label }}
        </option>
      </select>
      <p v-if="technicianName" class="wrap-anywhere text-xs">
        {{ technicianName }}
      </p>
    </div>
    <div class="flex flex-col items-end justify-center gap-2 @2xl:items-center">
      <button
        type="button"
        :disabled="disabled || request.status === 'closed'"
        class="w-25 max-w-full cursor-pointer rounded-[15px] bg-[#351303] py-1.5 text-white disabled:cursor-default disabled:opacity-50"
        @click="emit('status', 'closed')"
      >
        Закрыть
      </button>
      <button
        type="button"
        :disabled="disabled || request.status === 'closed'"
        class="w-25 max-w-full cursor-pointer rounded-[15px] bg-[#996F51] py-1.5 text-white disabled:cursor-default disabled:opacity-50"
        @click="emit('technicians')"
      >
        Мастера
      </button>
    </div>
  </li>
</template>
