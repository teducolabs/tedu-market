import { describe, expect, it } from 'vitest';
import { buildMetaDescription } from './course-description';

describe('buildMetaDescription', () => {
  it('uses a default sentence with the title when description is empty', () => {
    // Arrange / Act / Assert
    expect(buildMetaDescription('React', null)).toBe('Khóa học React tại TEDU Market.');
    expect(buildMetaDescription('React', '  \n ')).toBe('Khóa học React tại TEDU Market.');
  });

  it('collapses whitespace in a short description', () => {
    expect(buildMetaDescription('React', 'Học  React\ncăn bản')).toBe('Học React căn bản');
  });

  it('truncates a long description to 160 characters with an ellipsis', () => {
    // Arrange
    const result = buildMetaDescription('React', 'a'.repeat(300));

    // Assert
    expect(result).toHaveLength(160);
    expect(result.endsWith('…')).toBe(true);
  });
});
