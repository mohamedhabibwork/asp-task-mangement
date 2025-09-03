export interface ApiResponse<T> {
  success: boolean;
  data: T;
  message: string;
  errors: string[];
}

export interface ValidationError {
  field: string;
  message: string;
}
