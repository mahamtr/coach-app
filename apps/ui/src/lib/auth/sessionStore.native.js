import * as SecureStore from 'expo-secure-store';

const SESSION_KEY = 'coachapp.session.token';

export async function getStoredAccessToken() {
  return SecureStore.getItemAsync(SESSION_KEY);
}

export async function setStoredAccessToken(token) {
  await SecureStore.setItemAsync(SESSION_KEY, token);
}

export async function clearStoredAccessToken() {
  await SecureStore.deleteItemAsync(SESSION_KEY);
}
