import { Injectable } from '@angular/core';
import { HttpClient, HttpParams,HttpHeaders } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';

import {
  Task,
  CreateTaskRequest,
  UpdateTaskRequest,
  TaskQueryParams,
  PagedResult
} from '../models/task.model';
import { ApiResponse } from '../models/api-response.model';

@Injectable({
  providedIn: 'root'
})
export class TaskService {
  private readonly API_URL = `${environment.apiUrl}/api/v1/Tasks`;

  constructor(private http: HttpClient) { }

  getTasks(queryParams?: Partial<TaskQueryParams>): Observable<PagedResult<Task>> {
    let params = new HttpParams();

    if (queryParams) {
      if (queryParams.pageNumber) params = params.set('pageNumber', queryParams.pageNumber.toString());
      if (queryParams.pageSize) params = params.set('pageSize', queryParams.pageSize.toString());
      if (queryParams.searchTerm) params = params.set('searchTerm', queryParams.searchTerm);
      if (queryParams.isCompleted !== undefined) params = params.set('isCompleted', queryParams.isCompleted.toString());
      if (queryParams.priority) params = params.set('priority', queryParams.priority.toString());
      if (queryParams.dueDateFrom) params = params.set('dueDateFrom', queryParams.dueDateFrom.toISOString());
      if (queryParams.dueDateTo) params = params.set('dueDateTo', queryParams.dueDateTo.toISOString());
      if (queryParams.sortBy) params = params.set('sortBy', queryParams.sortBy);
      if (queryParams.sortDirection) params = params.set('sortDirection', queryParams.sortDirection);
    }

    return this.http.get<ApiResponse<PagedResult<Task>>>(this.API_URL, { params })
      .pipe(
        map(response => response.data)
      );
  }

  getTask(id: string): Observable<Task> {
    return this.http.get<ApiResponse<Task>>(`${this.API_URL}/${id}`)
      .pipe(
        map(response => response.data)
      );
  }

  createTask(request: CreateTaskRequest, idempotencyKey?: string): Observable<Task> {
    const headers = new HttpHeaders({
      ...(idempotencyKey? { 'Idempotency-Key': idempotencyKey} : {}),
    });

    return this.http.post<ApiResponse<Task>>(this.API_URL, request, { headers })
      .pipe(
        map(response => response.data)
      );
  }

  updateTask(id: string, request: UpdateTaskRequest): Observable<Task> {
    return this.http.put<ApiResponse<Task>>(`${this.API_URL}/${id}`, request)
      .pipe(
        map(response => response.data)
      );
  }

  deleteTask(id: string): Observable<void> {
    return this.http.delete<ApiResponse<void>>(`${this.API_URL}/${id}`)
      .pipe(
        map(() => void 0)
      );
  }

  toggleTaskStatus(id: string): Observable<Task> {
    return this.http.patch<ApiResponse<Task>>(`${this.API_URL}/${id}/toggle-status`, {},)
      .pipe(
        map(response => response.data)
      );
  }

  searchTasks(searchTerm: string): Observable<Task[]> {
    const params = new HttpParams().set('searchTerm', searchTerm);

    return this.http.get<ApiResponse<Task[]>>(`${this.API_URL}/search`, { params })
      .pipe(
        map(response => response.data)
      );
  }

  getTaskStatistics(): Observable<any> {
    return this.http.get<ApiResponse<any>>(`${this.API_URL}/statistics`)
      .pipe(
        map(response => response.data)
      );
  }

  // Helper method to generate idempotency keys
  generateIdempotencyKey(): string {
    return `task-${Date.now()}-` + crypto.randomUUID();
  }
}
