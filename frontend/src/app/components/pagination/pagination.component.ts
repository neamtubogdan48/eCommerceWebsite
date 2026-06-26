import { Component, EventEmitter, Input, Output } from '@angular/core';

// Reusable pagination component
@Component({
  selector: 'app-pagination',
  templateUrl: './pagination.component.html',
  styleUrls: ['./pagination.component.css']
})
export class PaginationComponent {
  @Input() currentPage = 1;
  @Input() totalItems = 0;
  @Input() pageSize = 10;

  @Output() pageChanged = new EventEmitter<number>();

  get totalPages(): number {
    const safePageSize = this.pageSize > 0 ? this.pageSize : 1;
    return Math.max(1, Math.ceil(this.totalItems / safePageSize));
  }

  // Render a simple 1..N page list for the pager buttons.
  get pageNumbers(): number[] {
    return Array.from({ length: this.totalPages }, (_, index) => index + 1);
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages || page === this.currentPage) {
      return;
    }

    this.pageChanged.emit(page);
  }
}