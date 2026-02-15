import { apiPost } from './api';

export interface BranchInfo {
  id: string;
  name: string;
}

export interface UserInfo {
  id: string;
  username: string;
  role: string;
  tenantId: string;
  tenantName: string;
  branches: BranchInfo[];
}

export interface LoginResponse {
  token: string;
  user: UserInfo;
}

export async function login(username: string, password: string): Promise<LoginResponse> {
  const data = await apiPost<LoginResponse>('/api/auth/login', { username, password });
  if (typeof window !== 'undefined') {
    localStorage.setItem('token', data.token);
    localStorage.setItem('user', JSON.stringify(data.user));
  }
  return data;
}

export function logout(): void {
  if (typeof window !== 'undefined') {
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    window.location.href = '/login';
  }
}

export function getToken(): string | null {
  if (typeof window !== 'undefined') {
    return localStorage.getItem('token');
  }
  return null;
}

export function getUser(): UserInfo | null {
  if (typeof window !== 'undefined') {
    const data = localStorage.getItem('user');
    if (data) return JSON.parse(data);
  }
  return null;
}

export function isAuthenticated(): boolean {
  return !!getToken();
}

export function canCreate(): boolean {
  const user = getUser();
  return user?.role === 'Admin' || user?.role === 'User';
}
