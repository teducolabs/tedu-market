import { describe, expect, it } from 'vitest';
import { getApiUrl } from './api-client';

describe('getApiUrl', () => {
  it('trims trailing slashes when API_URL is set', () => {
    // Arrange / Act / Assert
    expect(getApiUrl(' https://api.example.com// ')).toBe('https://api.example.com');
  });

  it('throws when API_URL is missing or blank', () => {
    // Arrange / Act / Assert
    expect(() => getApiUrl(undefined)).toThrow('API_URL');
    expect(() => getApiUrl('  ')).toThrow('API_URL');
  });
});
