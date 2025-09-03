import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class CorsTestService {
  private readonly API_URL = environment.apiUrl;

  constructor(private http: HttpClient) {}

  // Test basic connectivity without CORS
  testBasicConnection(): Observable<any> {
    return this.http.get(`${this.API_URL}/health`, { 
      responseType: 'text',
      observe: 'response'
    });
  }

  // Test the specific toggle-status endpoint
  testToggleStatus(taskId: string, token: string): Observable<any> {
    const headers = new HttpHeaders({
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json',
      'Accept': 'application/json'
    });

    return this.http.patch(
      `${this.API_URL}/api/v1/Tasks/${taskId}/toggle-status`, 
      {}, 
      { 
        headers,
        observe: 'response'
      }
    );
  }

  // Test with different HTTP methods
  testOptionsRequest(taskId: string): Observable<any> {
    return this.http.options(`${this.API_URL}/api/v1/Tasks/${taskId}/toggle-status`, {
      observe: 'response'
    });
  }

  // Test preflight request
  testPreflight(taskId: string): Observable<any> {
    const headers = new HttpHeaders({
      'Content-Type': 'application/json',
      'Accept': 'application/json'
    });

    return this.http.patch(
      `${this.API_URL}/api/v1/Tasks/${taskId}/toggle-status`, 
      {}, 
      { 
        headers,
        observe: 'response'
      }
    );
  }
}
