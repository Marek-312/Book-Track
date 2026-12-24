import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Book } from '../core/models';

@Component({
  selector: 'app-book-card',
  imports: [RouterLink],
  templateUrl: './book-card.html',
  styleUrl: './book-card.css',
})
export class BookCardComponent {
  readonly book = input.required<Book>();
  protected readonly imageFailed = signal(false);

  protected readonly coverUrl = computed(() => {
    const url = this.book().coverUrl?.trim();
    return url ? url : null;
  });

  protected readonly ratingLabel = computed(() => {
    const rating = this.book().rating;
    if (rating === null || rating === undefined || rating < 0) {
      return 'Not rated';
    }
    return `${rating.toFixed(1)} / 5`;
  });
}
