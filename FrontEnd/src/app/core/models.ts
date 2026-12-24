export interface ApiError {
  code: string;
  message: string;
  type: number;
}

export interface Result<T> {
  isSucces: boolean;
  value: T | null;
  error: ApiError | null;
}

export interface User {
  id: string;
  username: string;
  email: string;
  bio?: string;
  avatarUrl?: string;
  joinedAt?: string;
}

export interface LoginResponse {
  jwtToken: Result<string>;
}

export interface RegisterResponse {
  id: string;
  username: string;
  email: string;
}

export interface Book {
  id: string;
  title: string;
  author: string;
  isbn: string;
  edition: string;
  editionNum?: number | null;
  publishedYear?: number | null;
  coverUrl?: string | null;
  rating?: number | null;
  amountOfRatings?: number | null;
  ratingSum?: number | null;
}

export type ShelfStatus = 'WANTS_TO_READ' | 'STARTED_READING' | 'HAS_READ';

export interface MyBook extends Book {
  status: ShelfStatus | string;
  myRating?: number | null;
  myReview?: string | null;
}

export interface CreateBookPayload {
  title: string;
  author: string;
  isbn: string;
  edition: string;
  editionNum: number;
  publishedYear: number;
  coverUrl: string | null;
}

export interface Recommendation {
  friendId: string;
  username: string;
  bookId: string;
  bookTitle: string;
  activityType: 'WANTS_TO_READ' | 'STARTED_READING' | 'HAS_READ' | string;
  createdAt: string;
}

export interface Friend {
  id: string;
  username: string;
}

export type Relationship = 'friends' | 'request_sent' | 'request_received' | 'none';

export interface UserSearchResult {
  id: string;
  username: string;
  relationship: Relationship;
}
