# E-Commerce Web Application

 A full-stack e-commerce platform built to manage inventory and process customer orders. The backend uses a .NET REST API and an MS SQL Server database (via ADO.NET) to handle everything from role-based access control to the core purchasing flow. The main logic focuses on the checkout system, where it calculates cart totals, enforces conditional shipping rules, and applies exclusive or cumulative discount codes. An Angular frontend connects to this API to provide the user interface. 

## Prerequisites
Before you begin, ensure you have the following installed on your machine:
* **Node.js** and **npm**
* **Angular CLI** (install globally via `npm install -g @angular/cli`)
* **.NET 8 SDK**
* **Microsoft SQL Server** (and SQL Server Management Studio)

## Database Setup
1. Open SQL Server Management Studio (SSMS).
2. Right-click on **Databases** and select **Restore Database...**
3. Select **Device** and browse to the provided `.bak` file.
4. Complete the restoration process.
5. Update the `DefaultConnection` string in the backend's `appsettings.json` to match your local SQL Server instance name.

## How to Run the Project

### 1. Start the Backend (.NET 8 API)
1. Open a terminal and navigate to the `backend` directory:
    ```bash
    cd backend
   ```
2. Restore the NuGet packages:
   ```bash
   dotnet restore
   ```
3. Run the application:
   ```bash
   dotnet run
   ```

### 2. Start the Frontend (Angular)
1. Open a new terminal and navigate to the `frontend` directory:
   ```bash
   cd frontend
   ```
2. Install the required dependencies:
   ```bash
   npm install
   ```
3. Start the Angular development server:
   ```bash
   npm start
   ```
4. Open your browser and navigate to `http://localhost:4200`.

### 3. Running Tests
**Backend Unit Tests (xUnit & Moq):**
1. Open a terminal in the `backend` directory:
   ```bash
   cd backend
   ```
2. Run the tests and generate a `.trx` report (used by the Admin Dashboard):
   ```bash
   dotnet test "backend\Tests\ECommerceWebsite.Tests.csproj" --logger "trx;LogFileName=backend-tests.trx"
   ```

---

## Admin account credentials
Use the following credentials to test the Client and Administrator functionalities:
Email                   Password   
admin@gaindepot.com     12345678   

## Components Needed

Below is the complete list of Angular components used in this application, covering both the client shopping experience and the admin management dashboard:

**Core Shopping Flow:**
* **ProductListComponent**: Displays the list of products fetched from the API with sorting, filtering, and an "Add to Cart" button.
* **ProductDetailComponent**: Displays detailed information about a specific product, including description, brand, category, and a "Notify Me" button.
* **CartComponent**: Displays the selected items, quantities, and a calculated total price (including promo codes and shipping rules).
* **CheckoutComponent**: A simple form capturing a shipping address, contact details, and a "Place Order" button, with dynamic routing for payment methods.
* **CardPaymentComponent**: A secure reactive form for capturing and validating credit card details before order finalization.
* **OrderConfirmationComponent**: Displays a success message, the final order summary, and the assigned Order ID after a successful purchase.

**Authentication & User Profile:**
* **RegisterUserComponent**: A simple form allowing the user to create an account.
* **LoginComponent**: A simple form allowing the user to login.
* **UserProfileComponent**: Allows the user to update their personal information, change their password securely, and view their Order History.

**Shared & Navigation:**
* **NavbarComponent**: Provides site navigation, a reactive cart badge, user authentication state (Login/Logout), and a dropdown for notifications.
* **PaginationComponent**: A reusable component handling server-side pagination across products, orders, and admin tables.
* **ToastComponent**: A global notification UI element for displaying alerts.

**Admin Dashboard:**
* **AdminDashboardComponent**: The central hub for administrators, featuring collapsible sections for managing the store.
* **ProductFormComponent**: A reactive form for creating or editing products.