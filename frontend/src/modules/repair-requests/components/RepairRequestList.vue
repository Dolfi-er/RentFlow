<script setup lang="ts">
  import type { RepairRequest, RepairStatus, RepairTechnician } from '../types'
  import RepairRequestItem from './RepairRequestItem.vue'

  defineProps<{
    requests: RepairRequest[]
    technicians: RepairTechnician[]
    disabled: boolean
  }>()

  const emit = defineEmits<{
    status: [request: RepairRequest, status: RepairStatus]
    technicians: [request: RepairRequest]
  }>()
</script>

<template>
  <ul class="@container flex flex-1 flex-col gap-2 px-3 pt-5">
    <RepairRequestItem
      v-for="request in requests"
      :key="request.id"
      :request="request"
      :technician-name="technicians.find(({ id }) => id === request.technicianId)?.name"
      :disabled="disabled"
      @status="emit('status', request, $event)"
      @technicians="emit('technicians', request)"
    />
  </ul>
</template>
