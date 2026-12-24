import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, catchError, forkJoin, of } from 'rxjs';
import { BookService } from '../../core/book.service';
import { getErrorMessage } from '../../core/api.utils';
import { Book, MyBook, ShelfStatus } from '../../core/models';

type ShelfButtonStatus = 'WANTS_TO_READ' | 'STARTED_READING' | 'HAS_READ';

@Component({
  selector: 'app-book-detail',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './book-detail.html',
  styleUrl: './book-detail.css',
})
export class BookDetailPage implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly bookService = inject(BookService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly currentId = signal<string | null>(null);
  protected readonly book = signal<Book | null>(null);
  protected readonly myEntry = signal<MyBook | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly coverFailed = signal(false);

  protected readonly actionLoading = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly actionSuccess = signal<string | null>(null);

  protected readonly ratingOptions = [5, 4, 3, 2, 1];

  protected readonly reviewForm = this.fb.nonNullable.group({
    rating: [''],
    rateText: [''],
  });

  protected readonly coverUrl = computed(() => {
    const url = this.book()?.coverUrl?.trim();
    return url ? url : null;
  });

  protected readonly status = computed<ShelfStatus | null>(() => {
    const entry = this.myEntry();
    return entry ? (entry.status as ShelfStatus) : null;
  });

  protected readonly isFinished = computed(() => this.status() === 'HAS_READ');

  protected readonly averageRatingLabel = computed(() => {
    const book = this.book();
    if (!book) {
      return '';
    }
    const rating = book.rating;
    if (rating === null || rating === undefined || rating < 0) {
      return 'Not rated';
    }
    return `${rating.toFixed(1)} / 5`;
  });

  protected readonly ratingsCountLabel = computed(() => {
    const count = this.book()?.amountOfRatings ?? 0;
    return count === 1 ? '1 rating' : `${count} ratings`;
  });

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const id = params.get('id');
      this.currentId.set(id);
      this.book.set(null);
      this.myEntry.set(null);
      this.actionError.set(null);
      this.actionSuccess.set(null);
      this.actionLoading.set(null);
      if (!id) {
        this.loading.set(false);
        this.error.set('No book was selected.');
        return;
      }
      this.fetchDetail(id, 'initial');
    });
  }

  protected reload(): void {
    const id = this.currentId();
    if (id) {
      this.fetchDetail(id, 'initial');
    }
  }

  private fetchDetail(id: string, mode: 'initial' | 'refresh'): void {
    if (mode === 'initial') {
      this.loading.set(true);
      this.error.set(null);
    }
    forkJoin({
      book: this.bookService.getBook(id),
      mine: this.bookService.getMyBooks(),
    })
      .pipe(
        catchError((error: unknown) => {
          if (mode === 'initial') {
            this.error.set(getErrorMessage(error));
            this.loading.set(false);
          } else {
            this.actionError.set(getErrorMessage(error));
          }
          return of(null);
        }),
      )
      .subscribe((result) => {
        if (result === null) {
          return;
        }
        this.book.set(result.book);
        const entry = result.mine.find((item) => item.id === id) ?? null;
        this.myEntry.set(entry);
        this.coverFailed.set(false);
        this.reviewForm.patchValue({
          rating: entry?.myRating !== null && entry?.myRating !== undefined ? String(entry.myRating) : '',
          rateText: entry?.myReview ?? '',
        });
        this.loading.set(false);
      });
  }

  protected setShelf(target: ShelfButtonStatus): void {
    const book = this.book();
    if (!book || this.actionLoading() !== null) {
      return;
    }
    if (this.status() === target) {
      return;
    }
    this.actionLoading.set(target);
    this.actionError.set(null);
    this.actionSuccess.set(null);

    let request$: Observable<boolean>;
    switch (target) {
      case 'WANTS_TO_READ':
        request$ = this.bookService.wantToRead(book.id);
        break;
      case 'STARTED_READING':
        request$ = this.bookService.startReading(book.id);
        break;
      case 'HAS_READ':
        request$ = this.bookService.finishReading(book.id, {});
        break;
    }

    request$.subscribe({
      next: () => {
        this.actionLoading.set(null);
        this.actionSuccess.set(this.shelfMessage(target));
        this.fetchDetail(book.id, 'refresh');
      },
      error: (error: unknown) => {
        this.actionLoading.set(null);
        this.actionError.set(getErrorMessage(error));
      },
    });
  }

  protected saveReview(): void {
    const book = this.book();
    if (!book || this.actionLoading() !== null) {
      return;
    }
    const raw = this.reviewForm.getRawValue();
    const rating = raw.rating ? Number(raw.rating) : null;
    const rateText = raw.rateText.trim();

    if (rating === null && !rateText) {
      this.actionSuccess.set(null);
      this.actionError.set('Choose a rating or write a review before saving.');
      return;
    }

    this.actionLoading.set('review');
    this.actionError.set(null);
    this.actionSuccess.set(null);

    this.bookService.finishReading(book.id, { rating, rateText: rateText || null }).subscribe({
      next: () => {
        this.actionLoading.set(null);
        this.actionSuccess.set('Your rating and review were saved.');
        this.fetchDetail(book.id, 'refresh');
      },
      error: (error: unknown) => {
        this.actionLoading.set(null);
        this.actionError.set(getErrorMessage(error));
      },
    });
  }

  private shelfMessage(status: ShelfButtonStatus): string {
    switch (status) {
      case 'WANTS_TO_READ':
        return 'Saved to Want to read.';
      case 'STARTED_READING':
        return 'Moved to Reading.';
      case 'HAS_READ':
        return 'Moved to Finished. You can now add a rating and review.';
    }
  }
}
