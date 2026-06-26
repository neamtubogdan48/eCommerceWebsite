import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { TestResult } from '../models/test-result.model';

@Injectable({ providedIn: 'root' })
export class DiagnosticsService {
  private readonly diagnosticsUrl = '/api/diagnostics';

  constructor(private readonly http: HttpClient) {}

  getUnitTestReports(): Observable<TestResult[]> {
    return this.http.get<TestResult[]>(`${this.diagnosticsUrl}/tests`);
  }
}
