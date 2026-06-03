<script setup lang="ts">
  import { inject, type Ref } from 'vue'

  const query = inject<Ref<string>>('facility-query')
</script>

<template>
  <div class="w-106.25 bg-[#072768] rounded-[180px] flex justify-between gap-4 pl-5 py-1 pr-1">
    <div class="flex flex-1">
      <input
        v-model="query"
        type="text"
        class="text-[16px] text-white leading-8 w-full outline-none border-none"
        placeholder="Введите текст..."
      />
    </div>
    <button class="size-12 rounded-full bg-[#5079B2] flex justify-center items-center">
      <img src="@/assets/svg/facilities/search.svg" alt="Search logo" />
    </button>
  </div>
</template>
