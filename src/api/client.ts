export const API_BASE_URL = import.meta.env.VITE_API_URL ?? "http://localhost:5236";
const TOKEN_KEY = "sabor.token";
export const EVENTO_SESSAO_EXPIRADA = "sabor:sessao-expirada";

export function getToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function setToken(token: string): void {
  localStorage.setItem(TOKEN_KEY, token);
}

export function clearToken(): void {
  localStorage.removeItem(TOKEN_KEY);
}

export class ApiError extends Error {
  readonly status: number;
  readonly code: string | null;

  constructor(status: number, code: string | null, message: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.code = code;
  }
}

async function executar<T>(
  method: string,
  path: string,
  body: BodyInit | undefined,
  headersExtras: Record<string, string> = {},
): Promise<T> {
  const headers: Record<string, string> = { ...headersExtras };
  const token = getToken();
  if (token) headers["Authorization"] = `Bearer ${token}`;

  const response = await fetch(`${API_BASE_URL}${path}`, { method, headers, body });

  if (response.status === 401 && token) {
    clearToken();
    window.dispatchEvent(new Event(EVENTO_SESSAO_EXPIRADA));
  }

  if (response.status === 204) return undefined as T;

  const text = await response.text();
  const data = text ? JSON.parse(text) : null;

  if (!response.ok) {
    const message = data?.error?.message ?? data?.title ?? response.statusText;
    const code = data?.error?.code ?? null;
    throw new ApiError(response.status, code, message);
  }

  return data as T;
}

function json<T>(method: string, path: string, body?: unknown, headers: Record<string, string> = {}) {
  if (body === undefined) return executar<T>(method, path, undefined, headers);
  return executar<T>(method, path, JSON.stringify(body), {
    ...headers,
    "Content-Type": "application/json",
  });
}

export const api = {
  get: <T>(path: string) => json<T>("GET", path),
  post: <T>(path: string, body?: unknown, headers?: Record<string, string>) =>
    json<T>("POST", path, body, headers),
  put: <T>(path: string, body?: unknown) => json<T>("PUT", path, body),
  delete: <T>(path: string) => json<T>("DELETE", path),
  upload: <T>(path: string, form: FormData) => executar<T>("POST", path, form),
};
