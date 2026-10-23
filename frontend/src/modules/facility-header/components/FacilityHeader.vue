<script setup lang="ts">
  import HeadText from '@/shared/components/HeadText.vue'
  import LeftLines from '@/shared/components/LeftLines.vue'
  import { onMounted, ref } from 'vue'
  import type { TFacilityInfo } from '../types'
  import { fetchFacilityInfo } from '../api'
  import { useRoute } from 'vue-router'
  import TheModal from '@/shared/components/TheModal.vue'

  const facilityInfo = ref<TFacilityInfo>({
    address: '',
    town: '',
    street: '',
    houseNumber: 0,
    rentStatus: '',
  })

  const route = useRoute()
  onMounted(async () => {
    try {
      facilityInfo.value = await fetchFacilityInfo(route.params?.id as string)
    } catch (err) {
      console.log(err)
    }
  })

  const isModalOpen = ref<boolean>(false)
  const openModal = () => {
    isModalOpen.value = true
  }

  const closeModal = () => {
    isModalOpen.value = false
  }

  const changeStatus = () => {
    setTimeout(() => {
      closeModal()
      facilityInfo.value.rentStatus = 'Не сдаётся'
    }, 300)
  }
</script>

<template>
  <div class="flex justify-between">
    <HeadText :title="facilityInfo.address" subtitle="Ваш объект"></HeadText>
    <div class="flex gap-1 items-center">
      <p class="text-[32px] font-vioada font-normal">{{ facilityInfo.rentStatus }}</p>
      <button @click="openModal" class="size-10 cursor-pointer flex">
        <img src="@/assets/svg/facilities/down-arrow.svg" alt="Down arrow icon" />
      </button>
    </div>
    <TheModal class="z-100" :is-open="isModalOpen">
      <div class="min-h-60 w-150 bg-white rounded-4xl overflow-hidden flex">
        <LeftLines first-color="bg-[#351303]" second-color="bg-[#996F51]" :column-width="8" />
        <form @submit.prevent="changeStatus" class="flex flex-col justify-between py-5 px-4 w-full">
          <p class="text-center text-[20px] mt-6">
            Вы точно хотите сменить статус квартиры на <span class="font-bold">"Не сдаётся"</span>?
          </p>
          <div class="flex justify-between text-white mt-8">
            <button
              @click="closeModal"
              type="button"
              class="bg-[#5079B2] rounded-[20px] w-35 py-3 cursor-pointer"
            >
              Отмена
            </button>
            <button class="bg-[#072768] rounded-[20px] w-35 py-3 cursor-pointer" type="submit">
              Продолжить
            </button>
          </div>
        </form>
      </div>
    </TheModal>
  </div>
</template>
