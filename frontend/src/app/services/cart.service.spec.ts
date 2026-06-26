import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { computed, signal } from '@angular/core';
import { CartService } from './cart.service';
import { AuthService } from './auth.service';
import { CartItem } from '../models/cart-item.model';

class AuthServiceStub {
  private readonly loggedInSignal = signal(false);
  readonly isLoggedIn = computed(() => this.loggedInSignal());

  setLoggedIn(value: boolean): void {
    this.loggedInSignal.set(value);
  }
}

// Cart service tests covering guest cart management, authenticated cart API interactions
// and login cart sync behavior
describe('CartService', () => {
  let service: CartService;
  let httpMock: HttpTestingController;
  let authStub: AuthServiceStub;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [
        CartService,
        { provide: AuthService, useClass: AuthServiceStub }
      ]
    });

    service = TestBed.inject(CartService);
    httpMock = TestBed.inject(HttpTestingController);
    authStub = TestBed.inject(AuthService) as unknown as AuthServiceStub;
    localStorage.clear();
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should update cart signal and localStorage for guests', () => {
    const item = buildCartItem(1, 2);
    const setItemSpy = spyOn(localStorage, 'setItem').and.callThrough();

    service.addToCart(item).subscribe(result => {
      expect(result.length).toBe(1);
      expect(result[0].ProductId).toBe(1);
      expect(service.cartSignal().length).toBe(1);
      expect(service.cartSignal()[0].Quantity).toBe(2);
    });

    expect(setItemSpy).toHaveBeenCalledWith('guestCart', jasmine.any(String));
  });

  it('should post to API and avoid localStorage when logged in', () => {
    const item = buildCartItem(2, 1);
    const setItemSpy = spyOn(localStorage, 'setItem').and.callThrough();

    authStub.setLoggedIn(true);

    const initialLoad = httpMock.expectOne('/api/cart');
    expect(initialLoad.request.method).toBe('GET');
    initialLoad.flush([]);

    service.addToCart(item).subscribe(result => {
      expect(result.length).toBe(0);
    });

    const postRequest = httpMock.expectOne(req => req.url === '/api/cart' && req.method === 'POST');
    expect(postRequest.request.body).toEqual({ ProductId: 2, Quantity: 1 });
    postRequest.flush(null);

    const refreshRequest = httpMock.expectOne('/api/cart');
    expect(refreshRequest.request.method).toBe('GET');
    refreshRequest.flush([]);

    expect(setItemSpy).not.toHaveBeenCalled();
  });

  it('should sync guest cart on login and clear storage', () => {
    const item = buildCartItem(3, 4);
    localStorage.setItem('guestCart', JSON.stringify([item]));
    const removeItemSpy = spyOn(localStorage, 'removeItem').and.callThrough();

    authStub.setLoggedIn(true);

    const syncRequest = httpMock.expectOne('/api/cart/sync');
    expect(syncRequest.request.method).toBe('POST');
    expect(syncRequest.request.body).toEqual({
      Items: [{ ProductId: 3, Quantity: 4 }]
    });
    syncRequest.flush(null);

    const refreshRequest = httpMock.expectOne('/api/cart');
    expect(refreshRequest.request.method).toBe('GET');
    refreshRequest.flush([]);

    expect(removeItemSpy).toHaveBeenCalledWith('guestCart');
  });
});

function buildCartItem(productId: number, quantity: number): CartItem {
  // Build a cart snapshot that matches the frontend model shape
  return {
    ProductId: productId,
    Name: 'Sample',
    Price: 10,
    DiscountPercentage: 0,
    StockQuantity: 20,
    Quantity: quantity,
    ImagePath: 'image.png',
    Brand: 'Brand',
    Category: 'Category'
  };
}
