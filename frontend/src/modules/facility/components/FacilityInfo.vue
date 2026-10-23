<script setup lang="ts">
  import LeftLines from '@/shared/components/LeftLines.vue'
  import ImageList from './ImageList.vue'
  import { onMounted, ref } from 'vue'
  import type { TFacility } from '../types'
  import { fetchFacility } from '../api'
  import { useRoute } from 'vue-router'
  import { formatPrice } from '@/shared/utils'

  const facility = ref<TFacility>({
    address: {
      address: '',
      town: '',
      street: '',
      houseNumber: 0,
      entrance: 0,
      floor: 0,
    },
    info: {
      typeName: '',
      square: 0,
      roomCount: 0,
    },
    rentPrice: 0,
    rentStatus: '',
    description: '',
    applications: [],
  })

  const showTooltip = ref<boolean>(false)

  const route = useRoute()
  onMounted(async () => {
    try {
      facility.value = await fetchFacility(route.params?.id as string)
    } catch (err) {
      console.log(err)
    }
  })

  const handleCreateLink = () => {
    showTooltip.value = true
    setTimeout(() => {
      showTooltip.value = false
    }, 2000)
  }
</script>

<template>
  <div class="bg-white rounded-4xl overflow-hidden flex relative">
    <LeftLines first-color="bg-[#351303]" second-color="bg-[#996F51]" />
    <div class="flex-1 p-8 flex flex-col gap-10 min-w-0">
      <div class="flex flex-col gap-2 text-[20px]">
        <p>Адрес</p>
        <p class="font-normal">{{ facility.address.address }}</p>
      </div>
      <div class="flex flex-col gap-2 text-[20px]">
        <p>Фото</p>
        <ImageList :image-urls="facility.applications.map((a) => a.documentRef)" />
      </div>
      <div class="flex gap-10">
        <div class="flex flex-col gap-2 text-[20px]">
          <p>Подъезд</p>
          <p class="font-normal">{{ facility.address.entrance }}</p>
        </div>
        <div class="flex flex-col gap-2 text-[20px]">
          <p>Этаж</p>
          <p class="font-normal">{{ facility.address.floor }}</p>
        </div>
        <div class="flex flex-col gap-2 text-[20px]">
          <p>Тип</p>
          <p class="font-normal">{{ facility.info.typeName }}</p>
        </div>
      </div>
      <div class="flex gap-10">
        <div class="flex flex-col gap-2 text-[20px]">
          <p>Площадь</p>
          <p class="font-normal">{{ facility.info.square }}м<sup>2</sup></p>
        </div>

        <div class="flex flex-col gap-2 text-[20px]">
          <p>Количество комнат</p>
          <p class="font-normal">{{ facility.info.roomCount }}</p>
        </div>
      </div>
      <div class="flex flex-col gap-2 text-[20px]">
        <p>Цена (₽/месяц)</p>
        <p class="font-normal">{{ formatPrice(facility.rentPrice) }}</p>
      </div>
      <div class="flex flex-col gap-2 text-[20px]">
        <p>Описание</p>
        <p class="font-normal leading-[150%]">
          {{ facility.description }}
        </p>
      </div>
    </div>
    <div class="absolute right-[30px] top-[40px] flex flex-col gap-3 items-end">
      <div class="flex gap-4">
        <button class="size-10 cursor-pointer" title="Редактировать объект">
          <img src="@/assets/svg/facility/change.svg" alt="" />
        </button>
        <button
          class="size-10 cursor-pointer"
          title="Создать ссылку-приглашение"
          @click="handleCreateLink"
        >
          <img src="@/assets/svg/facility/create-link.svg" alt="Нажми на меня" />
        </button>
      </div>
      <Transition name="fade">
        <p v-if="showTooltip" class="whitespace-nowrap">Ссылка скопирована в буфер обмена</p>
      </Transition>
    </div>
  </div>
</template>

<style scoped>
  .fade-enter-active,
  .fade-leave-active {
    transition: opacity 0.3s ease;
  }

  .fade-enter-from,
  .fade-leave-to {
    opacity: 0;
  }
</style>
