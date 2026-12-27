export interface LoginRequest {
  userName: string;
  password: string;
}

export interface LoginResult {
  accessToken: string;
  userName: string;
  expiresInSeconds: number;
}
