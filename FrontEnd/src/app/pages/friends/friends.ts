import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, catchError, debounceTime, distinctUntilChanged, of } from 'rxjs';
import { FriendsService } from '../../core/friends.service';
import { getErrorMessage } from '../../core/api.utils';
import { Friend, Relationship, UserSearchResult } from '../../core/models';

interface SearchRequest {
  id: number;
  query: string;
}

@Component({
  selector: 'app-friends',
  imports: [ReactiveFormsModule],
  templateUrl: './friends.html',
  styleUrl: './friends.css',
})
export class FriendsPage implements OnInit {
  private readonly friendsService = inject(FriendsService);
  private readonly destroyRef = inject(DestroyRef);
  private searchSequence = 0;

  protected readonly friends = signal<Friend[]>([]);
  protected readonly friendsLoading = signal(true);
  protected readonly friendsError = signal<string | null>(null);

  protected readonly requests = signal<Friend[]>([]);
  protected readonly requestsLoading = signal(true);
  protected readonly requestsError = signal<string | null>(null);

  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly searchTerm = signal('');
  protected readonly searchResults = signal<UserSearchResult[]>([]);
  protected readonly searchLoading = signal(false);
  protected readonly searchError = signal<string | null>(null);
  protected readonly hasSearched = signal(false);

  protected readonly actionKey = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly actionSuccess = signal<string | null>(null);

  ngOnInit(): void {
    this.loadFriends();
    this.loadRequests();

    this.searchControl.valueChanges
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.runSearch(value));
  }

  protected loadFriends(): void {
    this.friendsLoading.set(true);
    this.friendsError.set(null);
    this.friendsService.getFriends().subscribe({
      next: (friends) => {
        this.friends.set(friends);
        this.friendsLoading.set(false);
      },
      error: (error: unknown) => {
        this.friendsError.set(getErrorMessage(error));
        this.friendsLoading.set(false);
      },
    });
  }

  protected loadRequests(): void {
    this.requestsLoading.set(true);
    this.requestsError.set(null);
    this.friendsService.getIncomingRequests().subscribe({
      next: (requests) => {
        this.requests.set(requests);
        this.requestsLoading.set(false);
      },
      error: (error: unknown) => {
        this.requestsError.set(getErrorMessage(error));
        this.requestsLoading.set(false);
      },
    });
  }

  protected runSearch(rawQuery: string): void {
    const query = rawQuery.trim();
    this.searchTerm.set(query);
    this.actionError.set(null);

    if (!query) {
      this.searchSequence++;
      this.searchResults.set([]);
      this.searchLoading.set(false);
      this.searchError.set(null);
      this.hasSearched.set(false);
      return;
    }

    const sequence = ++this.searchSequence;
    this.searchLoading.set(true);
    this.searchError.set(null);
    this.hasSearched.set(true);

    this.friendsService.searchUsers(query).subscribe({
      next: (results) => {
        if (sequence !== this.searchSequence) {
          return;
        }
        this.searchResults.set(results);
        this.searchLoading.set(false);
      },
      error: (error: unknown) => {
        if (sequence !== this.searchSequence) {
          return;
        }
        this.searchError.set(getErrorMessage(error));
        this.searchLoading.set(false);
      },
    });
  }

  protected retrySearch(): void {
    this.runSearch(this.searchControl.value);
  }

  protected relationshipLabel(relationship: Relationship): string {
    switch (relationship) {
      case 'friends':
        return 'Friends';
      case 'request_sent':
        return 'Request sent';
      case 'request_received':
        return 'Wants to connect';
      default:
        return '';
    }
  }

  protected sendRequest(user: UserSearchResult): void {
    this.runAction(
      `search:${user.id}:request`,
      this.friendsService.sendRequest(user.id),
      `Friend request sent to ${user.username}.`,
    );
  }

  protected acceptRequest(user: Friend): void {
    this.runAction(
      `request:${user.id}:accept`,
      this.friendsService.acceptRequest(user.id),
      `You are now friends with ${user.username}.`,
    );
  }

  protected acceptFromSearch(user: UserSearchResult): void {
    this.runAction(
      `search:${user.id}:accept`,
      this.friendsService.acceptRequest(user.id),
      `You are now friends with ${user.username}.`,
    );
  }

  protected refuseRequest(user: Friend): void {
    this.runAction(
      `request:${user.id}:refuse`,
      this.friendsService.refuseRequest(user.id),
      `Request from ${user.username} declined.`,
    );
  }

  protected unfollow(user: Friend): void {
    this.runAction(
      `friend:${user.id}:unfollow`,
      this.friendsService.unfollow(user.id),
      `${user.username} was removed from your friends.`,
    );
  }

  private runAction(key: string, request$: Observable<boolean>, successMessage: string): void {
    if (this.actionKey() !== null) {
      return;
    }
    this.actionKey.set(key);
    this.actionError.set(null);
    this.actionSuccess.set(null);

    request$.subscribe({
      next: () => {
        this.actionKey.set(null);
        this.actionSuccess.set(successMessage);
        this.loadFriends();
        this.loadRequests();
        if (this.searchControl.value.trim()) {
          this.runSearch(this.searchControl.value);
        }
      },
      error: (error: unknown) => {
        this.actionKey.set(null);
        this.actionError.set(getErrorMessage(error));
      },
    });
  }
}
