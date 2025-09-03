import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { TaskService } from './task';
import { Task, TaskPriority, CreateTaskRequest, UpdateTaskRequest, PagedResult } from '../models/task.model';
import { environment } from '../../../environments/environment';

describe('TaskService', () => {
  let service: TaskService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [TaskService]
    });
    service = TestBed.inject(TaskService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('getTasks', () => {
    it('should retrieve tasks successfully', () => {
      const mockTasks: Task[] = [
        {
          id: '1',
          title: 'Test Task',
          description: 'Test Description',
          isCompleted: false,
          priority: TaskPriority.Medium,
          userId: 'user1',
          version: 1,
          createdAt: new Date(),
          updatedAt: new Date()
        }
      ];

      const mockPagedResult: PagedResult<Task> = {
        data: mockTasks,
        pageNumber: 1,
        pageSize: 10,
        totalRecords: 1,
        totalPages: 1,
        hasPreviousPage: false,
        hasNextPage: false
      };

      service.getTasks().subscribe(result => {
        expect(result).toEqual(mockPagedResult);
        expect(result.data.length).toBe(1);
        expect(result.data[0].title).toBe('Test Task');
      });

      const req = httpMock.expectOne(`${environment.apiUrl}/api/v1/Tasks`);
      expect(req.request.method).toBe('GET');
      req.flush({ success: true, data: mockPagedResult, message: '', errors: [] });
    });

    it('should send query parameters correctly', () => {
      const queryParams = {
        pageNumber: 2,
        pageSize: 5,
        searchTerm: 'test',
        isCompleted: true,
        priority: TaskPriority.High
      };

      service.getTasks(queryParams).subscribe();

      const req = httpMock.expectOne(request =>
        request.url === `${environment.apiUrl}/api/v1/Tasks` &&
        request.params.get('pageNumber') === '2' &&
        request.params.get('pageSize') === '5' &&
        request.params.get('searchTerm') === 'test' &&
        request.params.get('isCompleted') === 'true' &&
        request.params.get('priority') === TaskPriority.High.toString()
      );
      expect(req.request.method).toBe('GET');
      req.flush({ success: true, data: { data: [], pageNumber: 2, pageSize: 5, totalRecords: 0, totalPages: 0, hasPreviousPage: true, hasNextPage: false }, message: '', errors: [] });
    });
  });

  describe('getTask', () => {
    it('should retrieve a single task', () => {
      const mockTask: Task = {
        id: '1',
        title: 'Test Task',
        description: 'Test Description',
        isCompleted: false,
        priority: TaskPriority.Medium,
        userId: 'user1',
        version: 1,
        createdAt: new Date(),
        updatedAt: new Date()
      };

      service.getTask('1').subscribe(task => {
        expect(task).toEqual(mockTask);
      });

      const req = httpMock.expectOne(`${environment.apiUrl}/api/v1/Tasks/1`);
      expect(req.request.method).toBe('GET');
      req.flush({ success: true, data: mockTask, message: '', errors: [] });
    });
  });

  describe('createTask', () => {
    it('should create a task successfully', () => {
      const createRequest: CreateTaskRequest = {
        title: 'New Task',
        description: 'New Description',
        priority: TaskPriority.High
      };

      const mockCreatedTask: Task = {
        id: '1',
        title: 'New Task',
        description: 'New Description',
        isCompleted: false,
        priority: TaskPriority.High,
        userId: 'user1',
        version: 1,
        createdAt: new Date(),
        updatedAt: new Date()
      };

      service.createTask(createRequest).subscribe(task => {
        expect(task).toEqual(mockCreatedTask);
      });

      const req = httpMock.expectOne(`${environment.apiUrl}/api/v1/Tasks`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(createRequest);
      req.flush({ success: true, data: mockCreatedTask, message: '', errors: [] });
    });

    it('should include idempotency key when provided', () => {
      const createRequest: CreateTaskRequest = {
        title: 'New Task',
        description: 'New Description',
        priority: TaskPriority.High
      };

      const idempotencyKey = 'test-key-123';

      service.createTask(createRequest, idempotencyKey).subscribe();

      const req = httpMock.expectOne(`${environment.apiUrl}/api/v1/Tasks`);
      expect(req.request.method).toBe('POST');
      expect(req.request.headers.get('Idempotency-Key')).toBe(idempotencyKey);
      req.flush({ success: true, data: {}, message: '', errors: [] });
    });
  });

  describe('updateTask', () => {
    it('should update a task successfully', () => {
      const updateRequest: UpdateTaskRequest = {
        title: 'Updated Task',
        description: 'Updated Description',
        priority: TaskPriority.Low
      };

      const mockUpdatedTask: Task = {
        id: '1',
        title: 'Updated Task',
        description: 'Updated Description',
        isCompleted: false,
        priority: TaskPriority.Low,
        userId: 'user1',
        version: 2,
        createdAt: new Date(),
        updatedAt: new Date()
      };

      service.updateTask('1', updateRequest).subscribe(task => {
        expect(task).toEqual(mockUpdatedTask);
      });

      const req = httpMock.expectOne(`${environment.apiUrl}/api/v1/Tasks/1`);
      expect(req.request.method).toBe('PUT');
      expect(req.request.body).toEqual(updateRequest);
      req.flush({ success: true, data: mockUpdatedTask, message: '', errors: [] });
    });
  });

  describe('deleteTask', () => {
    it('should delete a task successfully', () => {
      service.deleteTask('1').subscribe(result => {
        expect(result).toBeUndefined();
      });

      const req = httpMock.expectOne(`${environment.apiUrl}/api/v1/Tasks/1`);
      expect(req.request.method).toBe('DELETE');
      req.flush({ success: true, data: null, message: '', errors: [] });
    });
  });

  describe('toggleTaskStatus', () => {
    it('should toggle task status successfully', () => {
      const mockTask: Task = {
        id: '1',
        title: 'Test Task',
        description: 'Test Description',
        isCompleted: true,
        priority: TaskPriority.Medium,
        userId: 'user1',
        version: 2,
        createdAt: new Date(),
        updatedAt: new Date()
      };

      service.toggleTaskStatus('1').subscribe(task => {
        expect(task).toEqual(mockTask);
        expect(task.isCompleted).toBe(true);
      });

      const req = httpMock.expectOne(`${environment.apiUrl}/api/v1/Tasks/1/toggle-status`);
      expect(req.request.method).toBe('PATCH');
      req.flush({ success: true, data: mockTask, message: '', errors: [] });
    });
  });

  describe('generateIdempotencyKey', () => {
    it('should generate a unique idempotency key', () => {
      const key1 = service.generateIdempotencyKey();
      const key2 = service.generateIdempotencyKey();

      expect(key1).toMatch(/^task-\d+-[a-z0-9]+$/);
      expect(key2).toMatch(/^task-\d+-[a-z0-9]+$/);
      expect(key1).not.toBe(key2);
    });
  });
});
