import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { api } from '../lib/api'

// The UI only hides buttons for visitors as a convenience. The real protection is on the
// server: every write endpoint rejects requests without a valid admin login cookie.
export const useAuthStore = defineStore('auth', () => {
  const username = ref<string | null>(null)
  const isAdmin = computed(() => username.value !== null)

  async function load() {
    try {
      username.value = (await api.me()).username
    } catch {
      username.value = null
    }
  }

  async function login(user: string, password: string) {
    username.value = (await api.login(user, password)).username
  }

  async function logout() {
    await api.logout()
    username.value = null
  }

  return { username, isAdmin, load, login, logout }
})
