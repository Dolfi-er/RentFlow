<script setup lang="ts">
  import { computed, onMounted, provide, ref } from 'vue'
  import AddFacilityButton from './AddFacilityButton.vue'
  import FacilityList from './FacilityList.vue'
  import SearchBlock from './SearchBlock.vue'
  import type { TFacility } from '../types'
  import { fetchFacilities } from '../api'

  const facilities = ref<TFacility[]>([])
  onMounted(async () => {
    try {
      facilities.value = await fetchFacilities()
    } catch (err) {
      console.log(err)
    }
  })

  const facilityQuery = ref<string>('')
  provide('facility-query', facilityQuery)

  const filteredFacilities = computed(() => {
    if (!facilityQuery.value) return facilities.value
    return facilities.value.filter((facility) =>
      facility.address.toLowerCase().includes(facilityQuery.value.toLowerCase()),
    )
  })
</script>

<template>
  <section>
    <div class="mt-6 flex justify-between items-center">
      <div class="flex justify-between">
        <SearchBlock />
      </div>
      <AddFacilityButton />
    </div>
    <FacilityList v-if="filteredFacilities.length > 0" :facilities="filteredFacilities" />
    <p v-else class="mt-20 text-center text-[24px]">
      {{
        facilityQuery
          ? 'По фильтру ничего не найдено'
          : 'Пока нет добавленных объектов недвижимости'
      }}
    </p>
  </section>
</template>
