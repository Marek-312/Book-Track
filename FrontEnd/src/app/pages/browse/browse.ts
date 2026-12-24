import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { BookCardComponent } from '../../shared/book-card';
import { BookService } from '../../core/book.service';
import { getErrorMessage } from '../../core/api.utils';
import { Book, CreateBookPayload } from '../../core/models';

@Component({
  selector: 'app-browse',
  imports: [ReactiveFormsModule, BookCardComponent],
  templateUrl: './browse.html',
  styleUrl: './browse.css',
})
export class BrowsePage implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly bookService = inject(BookService);
  private readonly destroyRef = inject(DestroyRef);
  private requestSequence = 0;

  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly query = signal('');
  protected readonly books = signal<Book[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  protected readonly showAddForm = signal(false);
  protected readonly saving = signal(false);
  protected readonly saveError = signal<string | null>(null);
  protected readonly saveSuccess = signal<string | null>(null);

  protected readonly addForm = this.fb.nonNullable.group({
    title: ['', [Validators.required]],
    author: ['', [Validators.required]],
    isbn: ['', [Validators.required]],
    edition: ['', [Validators.required]],
    editionNum: [1, [Validators.required, Validators.min(1)]],
    publishedYear: [new Date().getFullYear(), [Validators.required, Validators.min(1), Validators.max(3000)]],
    coverUrl: [''],
  });

  ngOnInit(): void {
    this.searchControl.valueChanges
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.loadBooks(value));

    this.loadBooks('');
  }

  protected loadBooks(rawQuery: string): void {
    const query = rawQuery.trim();
    this.query.set(query);
    this.loading.set(true);
    this.error.set(null);
    const sequence = ++this.requestSequence;

    this.bookService.getBooks(query).subscribe({
      next: (books) => {
        if (sequence !== this.requestSequence) {
          return;
        }
        this.books.set(books);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        if (sequence !== this.requestSequence) {
          return;
        }
        this.error.set(getErrorMessage(error));
        this.loading.set(false);
      },
    });
  }

  protected toggleAddForm(): void {
    this.showAddForm.update((value) => !value);
    this.saveError.set(null);
    this.saveSuccess.set(null);
  }

  protected onSubmitBook(): void {
    if (this.addForm.invalid) {
      this.addForm.markAllAsTouched();
      return;
    }
    if (this.saving()) {
      return;
    }
    this.saving.set(true);
    this.saveError.set(null);
    this.saveSuccess.set(null);

    const raw = this.addForm.getRawValue();
    const payload: CreateBookPayload = {
      title: raw.title.trim(),
      author: raw.author.trim(),
      isbn: raw.isbn.trim(),
      edition: raw.edition.trim(),
      editionNum: Number(raw.editionNum),
      publishedYear: Number(raw.publishedYear),
      coverUrl: raw.coverUrl.trim() || null,
    };

    this.bookService.createBook(payload).subscribe({
      next: () => {
        this.saving.set(false);
        this.saveSuccess.set('Book added to the library.');
        this.addForm.reset({
          title: '',
          author: '',
          isbn: '',
          edition: '',
          editionNum: 1,
          publishedYear: new Date().getFullYear(),
          coverUrl: '',
        });
        this.loadBooks(this.searchControl.value);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.saveError.set(getErrorMessage(error));
      },
    });
  }
}
