const SESSION_KEY = 'coachapp.session.token';

export async function getStoredAccessToken() {
  return globalThis?.localStorage?.getItem(SESSION_KEY) ?? null;
}

export async function setStoredAccessToken(token) {
  globalThis?.localStorage?.setItem(SESSION_KEY, token);
}

export async function clearStoredAccessToken() {
  globalThis?.localStorage?.removeItem(SESSION_KEY);
}
