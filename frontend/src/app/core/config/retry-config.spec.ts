import { TestBed } from '@angular/core/testing';
import { readRetrySettings, RetryConfig } from './retry-config';

describe('RetryConfig', () => {
  it('reads mandatory retry settings from environment', () => {
    TestBed.configureTestingModule({});
    const config = TestBed.inject(RetryConfig);
    expect(config.settings.maxAttempts).toBe(3);
    expect(config.settings.baseDelayMs).toBe(200);
  });

  it('fails when AUTH_RETRY_MAX_ATTEMPTS is missing', () => {
    expect(() => readRetrySettings({ authRetryBaseDelayMs: 200 })).toThrowError(/AUTH_RETRY_MAX_ATTEMPTS/);
  });

  it('fails when AUTH_RETRY_BASE_DELAY_MS is missing', () => {
    expect(() => readRetrySettings({ authRetryMaxAttempts: 3 })).toThrowError(/AUTH_RETRY_BASE_DELAY_MS/);
  });
});
