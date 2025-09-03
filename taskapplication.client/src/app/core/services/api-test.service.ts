import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class ApiTestService {
  private readonly API_URL = environment.apiUrl;

  constructor(private http: HttpClient) {}

  // Test basic connectivity to the API
  testConnection(): Observable<any> {
    return this.http.get(`${this.API_URL}/api/v1/test`, {
      headers: {
        'Content-Type': 'application/json'
      }
    });
  }

  // Test CORS with a simple GET request
  testCors(): Observable<any> {
    return this.http.get(`${this.API_URL}/swagger/v1/swagger.json`);
  }

  // Test authentication endpoint
  testAuthEndpoint(): Observable<any> {
    return this.http.post(`${this.API_URL}/api/auth/test`, {}, {
      headers: {
        'Content-Type': 'application/json'
      }
    });
  }
}
