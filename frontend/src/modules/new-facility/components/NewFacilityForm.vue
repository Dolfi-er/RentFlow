<script setup lang="ts">
  import FilesForm from './FilesForm.vue'
  import FormButton from './FormButton.vue'
  import FormInput from './FormInput.vue'
  import type { TFacilityForm, TFacilityType } from '../types'
  import { onMounted, ref } from 'vue'
  import { fetchFacilityTypes, handleForm } from '../api'
  import { useRouter } from 'vue-router'

  const types = ref<TFacilityType[]>([])
  onMounted(async () => {
    try {
      types.value = await fetchFacilityTypes()
    } catch (err) {
      console.log(err)
    }
  })

  const facilityForm = ref<TFacilityForm>({
    address: {
      town: '',
      street: '',
      houseNumber: 0,
      entrance: 0,
      floor: 0,
    },
    typeId: '',
    square: 0,
    price: 0,
    roomCount: 0,
    images: [],
    description: '',
  })

  const router = useRouter()
  async function submitForm() {
    try {
      const facilityId = await handleForm(facilityForm.value)
      router.push({ name: 'facility', params: { id: facilityId } })
    } catch (err) {
      console.log(err)
    }
  }
</script>

<template>
  <section class="bg-white mt-10 rounded-4xl flex overflow-hidden min-w-0">
    <div class="flex gap-3">
      <div class="w-3 bg-[#351303]"></div>
      <div class="w-3 bg-[#996F51]"></div>
      <div class="w-3 bg-[#351303]"></div>
      <div class="w-3 bg-[#996F51]"></div>
    </div>
    <form @submit.prevent="submitForm" class="p-8 flex-1 flex flex-col gap-10 min-w-0">
      <FormInput
        v-model:input-value="facilityForm.address.town"
        tag="input"
        label="Город"
        name="town"
        placeholder="Название города"
        type="text"
      />
      <FormInput
        v-model:input-value="facilityForm.address.street"
        tag="input"
        label="Улица"
        name="street"
        placeholder="Название улицы"
        type="text"
      />
      <div class="flex gap-10 mb-10">
        <FormInput
          v-model:input-value="facilityForm.address.houseNumber"
          tag="input"
          label="Дом"
          name="house-number"
          placeholder="Номер дома"
          type="number"
          min="0"
        />
        <FormInput
          v-model:input-value="facilityForm.address.entrance"
          tag="input"
          label="Подъезд"
          name="entrance"
          placeholder="Номер подъезда"
          type="number"
          min="0"
        />
        <FormInput
          v-model:input-value="facilityForm.address.floor"
          tag="input"
          label="Этаж"
          name="floor"
          placeholder="Номер этажа"
          type="number"
          min="0"
        />
      </div>
      <div class="flex flex-col gap-3 max-w-1/3">
        <label for="type" class="text-[20px]">Тип квартиры</label>
        <select
          name="type"
          class="text-[16px] p-3 bg-[#F5F5F5] rounded-[20px]"
          v-model="facilityForm.typeId"
        >
          <option v-for="type in types" :key="type.id" :value="type.id">{{ type.name }}</option>
        </select>
      </div>
      <div class="flex gap-10 max-w-1/3">
        <FormInput
          v-model:input-value="facilityForm.square"
          tag="input"
          label="Площадь"
          name="square"
          placeholder="Площадь квартиры"
          type="number"
          min="0"
        />
        <FormInput
          v-model:input-value="facilityForm.roomCount"
          tag="input"
          label="Количество комнат"
          name="room-coune"
          placeholder="Колчество комнат"
          type="number"
          min="0"
        />
      </div>
      <FilesForm v-model:images="facilityForm.images" />
      <FormInput
        v-model:input-value="facilityForm.description"
        tag="textarea"
        label="Описание"
        name="description"
        placeholder="Введите описание"
        rows="4"
      />
      <FormInput
        v-model:input-value="facilityForm.price"
        tag="input"
        label="Цена (₽/месяц)"
        name="price"
        placeholder="Цена аренды"
        type="number"
        min="0"
      />
      <div class="flex gap-8 justify-end">
        <FormButton type="button" @click="$router.back()">Отмена</FormButton>
        <FormButton type="submit">Подтвердить</FormButton>
      </div>
    </form>
  </section>
</template>
