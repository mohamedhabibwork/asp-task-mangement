export enum TaskPriority {
  Low = 1,
  Medium = 2,
  High = 3,
  Critical = 4
}

export interface Task {
  id: string;
  title: string;
  description: string;
  isCompleted: boolean;
  completedAt?: Date;
  priority: TaskPriority;
  dueDate?: Date;
  userId: string;
  version: number;
  createdAt: Date;
  updatedAt?: Date;
}

export interface CreateTaskRequest {
  title: string;
  description: string;
  priority: TaskPriority;
  dueDate?: Date;
}

export interface UpdateTaskRequest {
  title: string;
  description: string;
  priority: TaskPriority;
  dueDate?: Date;
}

export interface TaskQueryParams {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  isCompleted?: boolean;
  priority?: TaskPriority;
  dueDateFrom?: Date;
  dueDateTo?: Date;
  sortBy: string;
  sortDirection: string;
}

export interface PagedResult<T> {
  data: T[];
  pageNumber: number;
  pageSize: number;
  totalRecords: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}
