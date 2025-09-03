import { Component, OnInit, ViewChild } from '@angular/core';
import { MatTableDataSource } from '@angular/material/table';
import { MatPaginator } from '@angular/material/paginator';
import { MatSort } from '@angular/material/sort';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { FormControl } from '@angular/forms';
import { debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { TaskService } from '../../../../core/services/task';
import { AuthService } from '../../../../core/services/auth';
import { CorsTestService } from '../../../../core/services/cors-test.service';
import { Task, TaskPriority, TaskQueryParams } from '../../../../core/models/task.model';
import { TaskFormComponent } from '../task-form/task-form';

@Component({
  selector: 'app-task-list',
  standalone: false,
  templateUrl: './task-list.html',
  styleUrl: './task-list.css'
})
export class TaskListComponent implements OnInit {
  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;

  displayedColumns: string[] = ['title', 'description', 'priority', 'isCompleted', 'createdAt', 'actions'];
  dataSource = new MatTableDataSource<Task>();
  
  isLoading = false;
  totalCount = 0;
  searchControl = new FormControl('');
  
  // Filter controls
  priorityFilter = new FormControl('');
  statusFilter = new FormControl('');
  
  TaskPriority = TaskPriority;

  constructor(
    private taskService: TaskService,
    private authService: AuthService,
    private corsTestService: CorsTestService,
    private dialog: MatDialog,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    this.setupSearchControl();
    this.loadTasks();
  }

  private setupSearchControl(): void {
    this.searchControl.valueChanges
      .pipe(
        debounceTime(300),
        distinctUntilChanged()
      )
      .subscribe(() => {
        this.loadTasks();
      });
  }

  loadTasks(): void {
    this.isLoading = true;
    
    const queryParams: Partial<TaskQueryParams> = {
      pageNumber: (this.paginator?.pageIndex || 0) + 1,
      pageSize: this.paginator?.pageSize || 10,
      searchTerm: this.searchControl.value || undefined,
      priority: this.priorityFilter.value ? Number(this.priorityFilter.value) as TaskPriority : undefined,
      isCompleted: this.statusFilter.value !== '' ? this.statusFilter.value === 'true' : undefined,
      sortBy: this.sort?.active || 'createdAt',
      sortDirection: this.sort?.direction || 'desc'
    };

    this.taskService.getTasks(queryParams).subscribe({
      next: (result) => {
        this.dataSource.data = result.data;
        this.totalCount = result.totalRecords;
        this.isLoading = false;
      },
      error: (error) => {
        console.error('Error loading tasks:', error);
        this.snackBar.open('Failed to load tasks', 'Close', { duration: 3000 });
        this.isLoading = false;
      }
    });
  }

  onPageChange(): void {
    this.loadTasks();
  }

  onSortChange(): void {
    this.loadTasks();
  }

  onFilterChange(): void {
    if (this.paginator) {
      this.paginator.firstPage();
    }
    this.loadTasks();
  }

  clearFilters(): void {
    this.searchControl.setValue('');
    this.priorityFilter.setValue('');
    this.statusFilter.setValue('');
    this.loadTasks();
  }

  openTaskDialog(task?: Task): void {
    const dialogRef = this.dialog.open(TaskFormComponent, {
      width: '600px',
      data: task || null
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.loadTasks();
      }
    });
  }

  toggleTaskStatus(task: Task): void {
    // First test CORS with a simple request
    this.testCorsBeforeToggle(task);
    
    this.taskService.toggleTaskStatus(task.id).subscribe({
      next: (updatedTask) => {
        const index = this.dataSource.data.findIndex(t => t.id === task.id);
        if (index !== -1) {
          this.dataSource.data[index] = updatedTask;
          this.dataSource._updateChangeSubscription();
        }
        this.snackBar.open(
          `Task marked as ${updatedTask.isCompleted ? 'completed' : 'pending'}`, 
          'Close', 
          { duration: 3000 }
        );
      },
      error: (error) => {
        console.error('Error toggling task status:', error);
        this.snackBar.open('Failed to update task status', 'Close', { duration: 3000 });
      }
    });
  }

  private testCorsBeforeToggle(task: Task): void {
    const token = this.authService.getToken();
    if (!token) {
      console.error('No auth token available');
      return;
    }

    // Test basic connection first
    this.corsTestService.testBasicConnection().subscribe({
      next: (response) => {
        console.log('Basic connection test successful:', response);
      },
      error: (error) => {
        console.error('Basic connection test failed:', error);
      }
    });

    // Test the specific endpoint
    this.corsTestService.testToggleStatus(task.id, token).subscribe({
      next: (response) => {
        console.log('Toggle status test successful:', response);
      },
      error: (error) => {
        console.error('Toggle status test failed:', error);
        console.error('Error details:', {
          status: error.status,
          statusText: error.statusText,
          message: error.message,
          headers: error.headers
        });
      }
    });
  }

  deleteTask(task: Task): void {
    if (confirm(`Are you sure you want to delete "${task.title}"?`)) {
      this.taskService.deleteTask(task.id).subscribe({
        next: () => {
          this.loadTasks();
          this.snackBar.open('Task deleted successfully', 'Close', { duration: 3000 });
        },
        error: (error) => {
          console.error('Error deleting task:', error);
          this.snackBar.open('Failed to delete task', 'Close', { duration: 3000 });
        }
      });
    }
  }

  getPriorityLabel(priority: TaskPriority): string {
    const labels = {
      [TaskPriority.Low]: 'Low',
      [TaskPriority.Medium]: 'Medium',
      [TaskPriority.High]: 'High',
      [TaskPriority.Critical]: 'Critical'
    };
    return labels[priority] || 'Unknown';
  }

  getPriorityColor(priority: TaskPriority): string {
    const colors = {
      [TaskPriority.Low]: 'primary',
      [TaskPriority.Medium]: 'accent',
      [TaskPriority.High]: 'warn',
      [TaskPriority.Critical]: 'warn'
    };
    return colors[priority] || 'primary';
  }

  logout(): void {
    this.authService.logout();
  }
}
