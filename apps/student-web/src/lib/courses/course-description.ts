const META_DESCRIPTION_MAX_LENGTH = 160;

/** Mô tả cho thẻ meta: Mô tả khóa học gộp khoảng trắng, cắt ở 160 ký tự; trống thì dùng câu mặc định theo Tiêu đề khóa học. */
export function buildMetaDescription(title: string, description: string | null): string {
  const text = (description ?? '').replace(/\s+/g, ' ').trim();
  if (text === '') {
    return `Khóa học ${title} tại TEDU Market.`;
  }
  return text.length <= META_DESCRIPTION_MAX_LENGTH
    ? text
    : `${text.slice(0, META_DESCRIPTION_MAX_LENGTH - 1).trimEnd()}…`;
}
