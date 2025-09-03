import { Component, Inject, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TaskService } from '../../../../core/services/task';
import { Task, TaskPriority, CreateTaskRequest, UpdateTaskRequest } from '../../../../core/models/task.model';

@Component({
  selector: 'app-task-form',
  standalone: false,
  templateUrl: './task-form.html',
  styleUrl: './task-form.css'
})
export class TaskFormComponent implements OnInit {
  taskForm!: FormGroup;
  isLoading = false;
  isEditMode = false;
  taskPriorities = [
    { value: TaskPriority.Low, label: 'Low' },
    { value: TaskPriority.Medium, label: 'Medium' },
    { value: TaskPriority.High, label: 'High' },
    { value: TaskPriority.Critical, label: 'Critical' }
  ];

  constructor(
    private fb: FormBuilder,
    private taskService: TaskService,
    private snackBar: MatSnackBar,
    public dialogRef: MatDialogRef<TaskFormComponent>,
    @Inject(MAT_DIALOG_DATA) public data: Task | null
  ) {
    this.isEditMode = !!data;
  }

  ngOnInit(): void {
    this.initializeForm();
  }

  private initializeForm(): void {
    this.taskForm = this.fb.group({
      title: [this.data?.title || '', [Validators.required, Validators.maxLength(200)]],
      description: [this.data?.description || '', [Validators.maxLength(1000)]],
      priority: [this.data?.priority || TaskPriority.Medium, [Validators.required]],
      dueDate: [this.data?.dueDate ? new Date(this.data.dueDate) : null]
    });
  }

  onSubmit(): void {
    if (this.taskForm.valid && !this.isLoading) {
      this.isLoading = true;

      if (this.isEditMode) {
        this.updateTask();
      } else {
        this.createTask();
      }
    }
  }

  private createTask(): void {
    const createRequest: CreateTaskRequest = {
      title: this.taskForm.value.title,
      description: this.taskForm.value.description,
      priority: this.taskForm.value.priority,
      dueDate: this.taskForm.value.dueDate
    };

    const idempotencyKey = this.taskService.generateIdempotencyKey();

    this.taskService.createTask(createRequest, idempotencyKey).subscribe({
      next: (task) => {
        this.isLoading = false;
        this.snackBar.open('Task created successfully!', 'Close', { duration: 3000 });
        this.dialogRef.close(task);
      },
      error: (error) => {
        this.isLoading = false;
        const errorMessage = error.error?.message || 'Failed to create task. Please try again.';
        this.snackBar.open(errorMessage, 'Close', { duration: 5000 });
      }
    });
  }

  private updateTask(): void {
    if (!this.data) return;

    const updateRequest: UpdateTaskRequest = {
      title: this.taskForm.value.title,
      description: this.taskForm.value.description,
      priority: this.taskForm.value.priority,
      dueDate: this.taskForm.value.dueDate
    };

    this.taskService.updateTask(this.data.id, updateRequest).subscribe({
      next: (task) => {
        this.isLoading = false;
        this.snackBar.open('Task updated successfully!', 'Close', { duration: 3000 });
        this.dialogRef.close(task);
      },
      error: (error) => {
        this.isLoading = false;
        const errorMessage = error.error?.message || 'Failed to update task. Please try again.';
        this.snackBar.open(errorMessage, 'Close', { duration: 5000 });
      }
    });
  }

  onCancel(): void {
    this.dialogRef.close();
  }

  getErrorMessage(fieldName: string): string {
    const field = this.taskForm.get(fieldName);
    if (field?.hasError('required')) {
      return `${this.getFieldDisplayName(fieldName)} is required`;
    }
    if (field?.hasError('maxlength')) {
      const maxLength = field.errors?.['maxlength']?.requiredLength;
      return `${this.getFieldDisplayName(fieldName)} cannot exceed ${maxLength} characters`;
    }
    return '';
  }

  private getFieldDisplayName(fieldName: string): string {
    const displayNames: { [key: string]: string } = {
      'title': 'Title',
      'description': 'Description',
      'priority': 'Priority',
      'dueDate': 'Due date'
    };
    return displayNames[fieldName] || fieldName;
  }
}
