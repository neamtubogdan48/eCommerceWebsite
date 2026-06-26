import { Component, OnInit, computed, signal, HostListener, ViewChild, ElementRef } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { CartService } from '../../services/cart.service';
import { NotificationItem, NotificationsService } from '../../services/notifications.service';

@Component({
  selector: 'app-navbar',
  templateUrl: './navbar.component.html',
  styleUrls: ['./navbar.component.css']
})
// Navbar component
export class NavbarComponent implements OnInit {
  readonly isAdmin = computed(() => this.authService.userRole() === 'Admin');
  readonly isLoggedIn = computed(() => this.authService.isLoggedIn());
  readonly cartCount = computed(() =>
    this.cartService.cartSignal().reduce((sum, item) => sum + item.Quantity, 0)
  );
  readonly isNotificationsOpen = signal(false);
  readonly isLoadingNotifications = signal(false);
  readonly notifications = signal<NotificationItem[]>([]);
  readonly unreadNotificationsCount = computed(() =>
    this.notifications().reduce((count, item) => count + (item.IsRead ? 0 : 1), 0)
  );

  @ViewChild('notificationsContainer') notificationsContainer?: ElementRef;

  // Initializes a new instance of navbar component
  constructor(
    private readonly authService: AuthService,
    private readonly cartService: CartService,
    private readonly notificationsService: NotificationsService,
    private readonly router: Router
  ) {}

  // Loads notifications when navbar initializes for authenticated users
  ngOnInit(): void {
    if (this.isLoggedIn()) {
      this.loadNotifications();
    }
  }

  // Toggles notifications dropdown and refreshes list when opened
  toggleNotifications(): void {
    const nextState = !this.isNotificationsOpen();
    this.isNotificationsOpen.set(nextState);

    if (nextState && this.isLoggedIn()) {
      this.loadNotifications();
    }
  }

  // Marks a notification as read and updates badge state
  markNotificationAsRead(notification: NotificationItem): void {
    if (notification.IsRead) {
      return;
    }

    // Mark the item first on the server, then update the in-memory list
    this.notificationsService.markRead(notification.Id).subscribe({
      next: () => {
        this.notifications.update(items =>
          items.map(item =>
            item.Id === notification.Id ? { ...item, IsRead: true } : item
          )
        );
      }
    });
  }

  // Formats notification timestamp for dropdown display
  formatNotificationDate(createdAt: string): string {
    const parsed = new Date(createdAt);
    return Number.isNaN(parsed.getTime()) ? '' : parsed.toLocaleString();
  }

  // Logs out the user and redirects to homepage
  logout(): void {
    this.authService.clearToken();
    this.isNotificationsOpen.set(false);
    this.notifications.set([]);
    this.router.navigateByUrl('/');
  }

  // Closes notifications panel when clicking outside of it
  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.isNotificationsOpen()) {
      return;
    }

    const target = event.target as HTMLElement;
    
    if (this.notificationsContainer && !this.notificationsContainer.nativeElement.contains(target)) {
      // Clicking outside the container collapses the dropdown
      this.isNotificationsOpen.set(false);
    }
  }

  // Loads current user notifications from backend
  private loadNotifications(): void {
    this.isLoadingNotifications.set(true);
    this.notificationsService.getMyNotifications().subscribe({
      next: items => {
        this.notifications.set(items ?? []);
        this.isLoadingNotifications.set(false);
      },
      error: () => {
        this.notifications.set([]);
        this.isLoadingNotifications.set(false);
      }
    });
  }
}
