import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { LoginComponent } from './components/auth/login/login.component';
import { RegisterComponent } from './components/auth/register/register.component';
import { UserProfileComponent } from './components/profile/user-profile.component';
import { ProductListComponent } from './components/products/product-list/product-list.component';
import { ProductDetailComponent } from './components/products/product-detail/product-detail.component';
import { CartComponent } from './components/cart/cart.component';
import { CheckoutComponent } from './components/checkout/checkout.component';
import { OrderConfirmationComponent } from './components/checkout/order-confirmation/order-confirmation.component';
import { AuthGuard } from './guards/auth.guard';
import { AdminGuard } from './guards/admin.guard';
import { AdminDashboardComponent } from './components/admin/admin-dashboard/admin-dashboard.component';
import { ProductFormComponent } from './components/admin/product-form/product-form.component';
import { PromoCodeFormComponent } from './components/admin/promo-code-form/promo-code-form.component';

const routes: Routes = [
  { path: '', component: ProductListComponent },
  { path: 'product/:slug', component: ProductDetailComponent },
  { path: 'cart', component: CartComponent },
  { path: 'checkout', component: CheckoutComponent, canActivate: [AuthGuard] },
  { path: 'checkout/confirm', component: OrderConfirmationComponent, canActivate: [AuthGuard] },
  { path: 'checkout/success/:id', component: OrderConfirmationComponent, canActivate: [AuthGuard] },
  { path: 'admin/products/new', component: ProductFormComponent, canActivate: [AdminGuard] },
  { path: 'admin/products/:id', component: ProductFormComponent, canActivate: [AdminGuard] },
    { path: 'admin/promo-codes/new', component: PromoCodeFormComponent, canActivate: [AdminGuard] },
    { path: 'admin/promo-codes/:id', component: PromoCodeFormComponent, canActivate: [AdminGuard] },
  { path: 'admin', component: AdminDashboardComponent, canActivate: [AdminGuard] },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'profile', component: UserProfileComponent }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
