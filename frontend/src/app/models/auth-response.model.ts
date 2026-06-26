// Auth response payload
export interface AuthResponseDto {
  AccessToken: string;
  ExpiresAtUtc: string;
  UserId: number;
  Email: string;
  Role: string;
}
