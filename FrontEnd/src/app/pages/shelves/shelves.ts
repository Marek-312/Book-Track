import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BookCardComponent } from '../../shared/book-card';
import { BookService } from '../../core/book.service';
import { getErrorMessage } from '../../core/api.utils';
import { MyBook, ShelfStatus } from '../../core/models';

interface ShelfDefinition {
  status: ShelfStatus;
  label: string;
  description: string;
  empty: string;
}

@Component({
  selector: 'app-shelves',
  imports: [RouterLink, BookCardComponent],
  templateUrl: './shelves.html',
  styleUrl: './shelves.css',
})
export class ShelvesPage implements OnInit {
  private readonly bookService = inject(BookService);

  protected readonly shelves: ShelfDefinition[] = [
    {
      status: 'WANTS_TO_READ',
      label: 'Want to read',
      description: 'Books waiting patiently for their turn.',
      empty: 'Nothing waiting here yet. Browse the library and add something to read next.',
    },
    {
      status: 'STARTED_READING',
      label: 'Reading',
      description: 'Books currently open on your nightstand.',
      empty: 'No books in progress. Pick one up from your Want to read shelf.',
    },
    {
      status: 'HAS_READ',
      label: 'Finished',
      description: 'Books you have closed for the last time.',
      empty: 'No finished books yet. When you finish one, it will settle here.',
    },
  ];

  protected readonly books = signal<MyBook[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly activeShelf = signal<ShelfStatus>('WANTS_TO_READ');

  protected readonly activeDefinition = computed(
    () => this.shelves.find((shelf) => shelf.status === this.activeShelf()) ?? this.shelves[0],
  );

  protected readonly activeBooks = computed(() =>
    this.books().filter((book) => book.status === this.activeShelf()),
  );

  protected readonly counts = computed<Record<ShelfStatus, number>>(() => {
    const result: Record<ShelfStatus, number> = {
      WANTS_TO_READ: 0,
      STARTED_READING: 0,
      HAS_READ: 0,
    };
    for (const book of this.books()) {
      if (book.status === 'WANTS_TO_READ' || book.status === 'STARTED_READING' || book.status === 'HAS_READ') {
        result[book.status]++;
      }
    }
    return result;
  });

  ngOnInit(): void {
    this.loadShelves();
  }

  protected loadShelves(): void {
    this.loading.set(true);
    this.error.set(null);
    this.bookService.getMyBooks().subscribe({
      next: (books) => {
        this.books.set(books);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(getErrorMessage(error));
        this.loading.set(false);
      },
    });
  }

  protected selectShelf(status: ShelfStatus): void {
    this.activeShelf.set(status);
  }

  protected onTabKeydown(event: KeyboardEvent): void {
    if (!['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) {
      return;
    }
    const tabs = Array.from(
      (event.currentTarget as HTMLElement).querySelectorAll<HTMLButtonElement>('[role="tab"]'),
    );
    const currentIndex = tabs.indexOf(document.activeElement as HTMLButtonElement);
    if (currentIndex < 0 || tabs.length === 0) {
      return;
    }
    event.preventDefault();
    let nextIndex = currentIndex;
    if (event.key === 'ArrowLeft') nextIndex = (currentIndex - 1 + tabs.length) % tabs.length;
    if (event.key === 'ArrowRight') nextIndex = (currentIndex + 1) % tabs.length;
    if (event.key === 'Home') nextIndex = 0;
    if (event.key === 'End') nextIndex = tabs.length - 1;
    this.selectShelf(this.shelves[nextIndex].status);
    tabs[nextIndex].focus();
  }
}
