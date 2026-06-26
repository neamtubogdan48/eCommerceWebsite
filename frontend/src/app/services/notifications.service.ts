import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

// Notification item returned by backend
export interface NotificationItem {
  Id: number;
  Message: string;
  IsRead: boolean;
  CreatedAt: string;
}

// Handles product alert subscriptions and user notifications API calls
@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private readonly notificationsUrl = '/api/notifications';

  // Initializes a new instance of notifications service
  constructor(private readonly http: HttpClient) {}

  // Subscribes the current user to alerts for a product
  subscribe(productId: number): Observable<{ success: boolean }> {
    return this.http.post<{ success: boolean }>(`${this.notificationsUrl}/subscribe/${productId}`, {});
  }

  // Unsubscribes the current user from alerts for a product
  unsubscribe(productId: number): Observable<{ success: boolean }> {
    return this.http.delete<{ success: boolean }>(`${this.notificationsUrl}/subscribe/${productId}`);
  }

  // Checks whether the current user is already subscribed to alerts for a product
  isSubscribed(productId: number): Observable<{ isSubscribed: boolean }> {
    return this.http.get<{ isSubscribed: boolean }>(`${this.notificationsUrl}/subscribed/${productId}`);
  }

  // Gets notifications for the current user
  getMyNotifications(): Observable<NotificationItem[]> {
    return this.http.get<NotificationItem[]>(`${this.notificationsUrl}/my-notifications`);
  }

  // Marks one notification as read
  markRead(notificationId: number): Observable<{ success: boolean }> {
    return this.http.patch<{ success: boolean }>(`${this.notificationsUrl}/${notificationId}/mark-read`, {});
  }
}
