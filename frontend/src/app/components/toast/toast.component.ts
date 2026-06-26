import { Component } from '@angular/core';
import { ToastService } from '../../services/toast.service';

@Component({
  selector: 'app-toast',
  templateUrl: './toast.component.html',
  styleUrls: ['./toast.component.css']
})
// Global toast popup component
export class ToastComponent {
  constructor(readonly toastService: ToastService) {}
}
