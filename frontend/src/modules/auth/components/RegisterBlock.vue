<script setup lang="ts">
  import { computed, onMounted, ref, watchEffect } from 'vue'
  import FormInput from './FormInput.vue'
  import { fetchRoles, submitRegisterForm } from '../api'
  import type { TRegisterForm, TRole } from '../types'
  import FormButton from './FormButton.vue'
  import { AxiosError } from 'axios'
  import { useRoute, useRouter } from 'vue-router'

  const roles = ref<TRole[]>([])
  onMounted(async () => {
    try {
      roles.value = await fetchRoles()
    } catch (err) {
      console.log(err)
    }
  })

  const registerForm = ref<TRegisterForm>({
    email: '',
    fullName: '',
    phoneNumber: '',
    roleId: '',
    password: '',
    repeatPassword: '',
  })

  const route = useRoute()
  const router = useRouter()
  const invitationToken = computed(() => {
    const { invitation } = route.query
    return typeof invitation === 'string' && invitation.trim() !== '' ? invitation : undefined
  })

  watchEffect(() => {
    if (invitationToken.value) {
      const tenantRole = roles.value.find((role) => role.name === 'Арендатор')
      if (tenantRole) registerForm.value.roleId = tenantRole.id
    }
  })

  const error = ref<string | null>(null)
  async function handleRegisterForm() {
    try {
      await submitRegisterForm(registerForm.value, invitationToken.value)

      router.push({ name: 'login' })
    } catch (err) {
      if (err instanceof AxiosError) {
        error.value = err.response?.data.errorMessage
      } else if (err instanceof Error) {
        error.value = err.message
      }
    }
  }
</script>

<template>
  <form @submit.prevent="handleRegisterForm">
    <h2 class="font-vioada text-[36px] mt-5 tracking-[0.01em]">Регистрация</h2>
    <div class="mt-8 flex flex-col gap-4">
      <FormInput
        label="ФИО"
        name="full-name"
        placeholder="Иванов Иван Иванович"
        type="text"
        v-model="registerForm.fullName"
        pattern="^[A-Za-zА-Яа-яЁё]+-[A-Za-zА-Яа-яЁё]+ [A-Za-zА-Яа-яЁё]+(?: [A-Za-zА-Яа-яЁё]+)?$|^[A-Za-zА-Яа-яЁё]+ [A-Za-zА-Яа-яЁё]+(?: [A-Za-zА-Яа-яЁё]+)?$"
      />
      <FormInput
        label="Почта"
        name="email"
        placeholder="example@email.com"
        type="email"
        v-model="registerForm.email"
      />
      <FormInput
        label="Номер телефона"
        name="phone"
        placeholder="+71234567890"
        type="phone"
        v-model="registerForm.phoneNumber"
      />
      <div class="flex flex-col gap-2 text-[16px] font-normal font-roboto">
        <label for="role">Роль</label>
        <select
          name="role"
          class="bg-white rounded-xl px-3 py-2.75 border border-[#D4D7E3]"
          v-model="registerForm.roleId"
        >
          <option v-for="role in roles" :key="role.id" :value="role.id">{{ role.name }}</option>
        </select>
      </div>
    </div>
    <div class="bg-[#CFDFE2] h-0.5 my-8"></div>
    <div class="mt-8 flex flex-col gap-4">
      <FormInput
        label="Пароль"
        name="password"
        placeholder="Минимум 8 символов"
        type="password"
        minlength="8"
        v-model:input-value="registerForm.password"
      />
      <FormInput
        label="Повторите пароль"
        name="repeat-password"
        placeholder="Минимум 8 символов"
        type="password"
        minlength="8"
        v-model:input-value="registerForm.repeatPassword"
      />
    </div>
    <p v-if="error" class="mt-6 text-[18px] text-center font-roboto font-normal text-[#cc1616]">
      {{ error }}
    </p>
    <FormButton class="mt-10">Зарегистрироваться</FormButton>
  </form>
</template>
