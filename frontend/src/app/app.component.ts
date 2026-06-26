import { Component } from '@angular/core';
import { CartService } from './services/cart.service';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
// Root application component
export class AppComponent {
  title = 'ecommerce-client';

  // Initializes a new instance of app component
  constructor(private readonly cartService: CartService) {}
}
