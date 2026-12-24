import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of, switchMap } from 'rxjs';
import { BookCardComponent } from '../../shared/book-card';
import { BookService } from '../../core/book.service';
import { RecommendationsService } from '../../core/recommendations.service';
import { getErrorMessage } from '../../core/api.utils';
import { Book, Recommendation } from '../../core/models';

@Component({
  selector: 'app-home',
  imports: [BookCardComponent, RouterLink, DatePipe],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class HomePage implements OnInit {
  private readonly bookService = inject(BookService);
  private readonly recommendationsService = inject(RecommendationsService);

  protected readonly topBooks = signal<Book[]>([]);
  protected readonly topLoading = signal(true);
  protected readonly topError = signal<string | null>(null);

  protected readonly activity = signal<Recommendation[]>([]);
  protected readonly activityLoading = signal(true);
  protected readonly activityError = signal<string | null>(null);

  ngOnInit(): void {
    this.loadTopBooks();
    this.loadActivity();
  }

  protected loadTopBooks(): void {
    this.topLoading.set(true);
    this.topError.set(null);
    this.bookService
      .getTopRatings(10)
      .pipe(
        switchMap((entries) =>
          entries.length
            ? forkJoin(entries.map((entry) => this.bookService.getBook(entry.id)))
            : of([] as Book[]),
        ),
        catchError((error: unknown) => {
          this.topError.set(getErrorMessage(error));
          return of(null);
        }),
      )
      .subscribe((books) => {
        if (books !== null) {
          this.topBooks.set(books);
        }
        this.topLoading.set(false);
      });
  }

  protected loadActivity(): void {
    this.activityLoading.set(true);
    this.activityError.set(null);
    this.recommendationsService.getRecent(10).subscribe({
      next: (items) => {
        this.activity.set(items);
        this.activityLoading.set(false);
      },
      error: (error: unknown) => {
        this.activityError.set(getErrorMessage(error));
        this.activityLoading.set(false);
      },
    });
  }

  protected activityLabel(activityType: string): string {
    switch (activityType) {
      case 'WANTS_TO_READ':
        return 'wants to read';
      case 'STARTED_READING':
        return 'started reading';
      case 'HAS_READ':
        return 'finished reading';
      default:
        return 'is reading';
    }
  }
}
