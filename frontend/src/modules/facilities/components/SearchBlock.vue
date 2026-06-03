<script setup lang="ts">
  import FilterBar from './FilterBar.vue'
  import SearchBar from './SearchBar.vue'
</script>

<template>
  <div class="flex items-center gap-2">
    <SearchBar />
    <FilterBar v-if="false" />
  </div>
</template>
