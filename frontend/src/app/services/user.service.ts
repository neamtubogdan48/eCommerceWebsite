import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { UserChangePasswordPayload, UserProfileResponseDto, UserProfileUpdatePayload } from '../models/user-profile.model';

// Handles user profile API calls
@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly userUrl = '/api/users';

  // Initializes a new instance of user service
  constructor(private readonly http: HttpClient) {}

  // Gets the current user profile
  getProfile(): Observable<UserProfileResponseDto> {
    return this.http.get<UserProfileResponseDto>(`${this.userUrl}/profile`);
  }

  // Updates the current user profile
  updateProfile(payload: UserProfileUpdatePayload): Observable<UserProfileResponseDto> {
    return this.http.put<UserProfileResponseDto>(`${this.userUrl}/profile`, payload);
  }

  // Changes the current user password
  changePassword(payload: UserChangePasswordPayload): Observable<void> {
    return this.http.put<void>(`${this.userUrl}/change-password`, payload);
  }
}
