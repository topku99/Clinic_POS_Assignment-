const API_BASE = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000';

interface ApiOptions {
  method?: string;
  body?: unknown;
  headers?: Record<string, string>;
}

export interface ErrorResponse {
  error: string;
  message: string;
  details?: unknown;
}

export class ApiError extends Error {
  status: number;
  data: ErrorResponse;

  constructor(status: number, data: ErrorResponse) {
    super(data.message);
    this.status = status;
    this.data = data;
  }
}

export async function api<T>(endpoint: string, options: ApiOptions = {}): Promise<T> {
  const token = typeof window !== 'undefined' ? localStorage.getItem('token') : null;

  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...options.headers,
  };

  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const res = await fetch(`${API_BASE}${endpoint}`, {
    method: options.method || 'GET',
    headers,
    body: options.body ? JSON.stringify(options.body) : undefined,
  });

  if (res.status === 401) {
    if (typeof window !== 'undefined') {
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      window.location.href = '/login';
    }
    throw new ApiError(401, { error: 'UNAUTHORIZED', message: 'Session expired' });
  }

  if (!res.ok) {
    let errorData: ErrorResponse;
    try {
      errorData = await res.json();
    } catch {
      errorData = { error: 'UNKNOWN_ERROR', message: `Request failed with status ${res.status}` };
    }
    throw new ApiError(res.status, errorData);
  }

  // Handle 204 No Content
  if (res.status === 204) return {} as T;

  return res.json();
}

// Typed API methods
export const apiGet = <T>(endpoint: string) => api<T>(endpoint);
export const apiPost = <T>(endpoint: string, body: unknown) => api<T>(endpoint, { method: 'POST', body });
export const apiPut = <T>(endpoint: string, body: unknown) => api<T>(endpoint, { method: 'PUT', body });
