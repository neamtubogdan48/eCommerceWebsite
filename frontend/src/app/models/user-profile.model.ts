// User profile response details
export interface UserProfileResponseDto {
  Id: number;
  FirstName: string;
  LastName: string;
  Email: string;
  PhoneNumber: string;
  Role: string;
}

// User profile update payload
export interface UserProfileUpdatePayload {
  FirstName: string;
  LastName: string;
  Email: string;
  PhoneNumber: string;
}

// User change password payload
export interface UserChangePasswordPayload {
  OldPassword: string;
  NewPassword: string;
}
