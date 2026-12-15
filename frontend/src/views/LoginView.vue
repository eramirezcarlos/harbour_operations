<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const auth = useAuthStore()
const router = useRouter()
const username = ref('')
const password = ref('')
const error = ref('')
const busy = ref(false)

async function submit() {
  error.value = ''
  busy.value = true
  try {
    await auth.login(username.value, password.value)
    password.value = ''
    router.push('/')
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <h1>Admin login</h1>
  <p>Anyone can browse the fleet. Log in to add vessels and tasks or complete jobs.</p>
  <form class="form" @submit.prevent="submit">
    <p v-if="error" class="field-error" role="alert">{{ error }}</p>
    <label>Username <input v-model="username" autocomplete="username" autocapitalize="none" autocorrect="off" spellcheck="false" required maxlength="100" /></label>
    <label>Password <input v-model="password" type="password" autocomplete="current-password" required maxlength="200" /></label>
    <button class="btn" :disabled="busy">Log in</button>
  </form>
</template>
