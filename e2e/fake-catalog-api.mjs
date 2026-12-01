// API giả cho e2e Web học viên: Server Component gọi API từ Node nên page.route không chặn được.
import http from 'node:http';
import { URL } from 'node:url';

const CATEGORY_WEB = '11111111-1111-4111-8111-111111111111';
const CATEGORY_DATA = '22222222-2222-4222-8222-222222222222';
const PORT = 5999;

const categories = [
  { categoryId: CATEGORY_WEB, name: 'Lập trình web' },
  { categoryId: CATEGORY_DATA, name: 'Dữ liệu' },
];

const courses = Array.from({ length: 13 }, (_, index) => {
  const isData = index % 2 === 1;
  return {
    courseId: `00000000-0000-4000-8000-${String(index).padStart(12, '0')}`,
    title: isData ? `Phân tích dữ liệu ${String(index)}` : `Lập trình web ${String(index)}`,
    slug: `khoa-hoc-${String(index)}`,
    price: 100000 * (index + 1),
    thumbnailUrl: null,
    categoryId: isData ? CATEGORY_DATA : CATEGORY_WEB,
    categoryName: isData ? 'Dữ liệu' : 'Lập trình web',
    instructorProfileId: '33333333-3333-4333-8333-333333333333',
    instructorDisplayName: 'Nguyễn Văn A',
  };
});

function normalize(text) {
  return text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .replace(/đ/g, 'd')
    .toLowerCase();
}

function sendJson(response, body) {
  response.writeHead(200, { 'Content-Type': 'application/json' });
  response.end(JSON.stringify(body));
}

http
  .createServer((request, response) => {
    const url = new URL(request.url ?? '/', `http://127.0.0.1:${String(PORT)}`);
    if (url.pathname === '/api/v1/categories') {
      sendJson(response, categories);
      return;
    }
    if (url.pathname === '/api/v1/courses') {
      const categoryId = url.searchParams.get('categoryId');
      const q = normalize(url.searchParams.get('q') ?? '');
      const sort = url.searchParams.get('sort');
      const pageNumber = Number(url.searchParams.get('pageNumber') ?? '1');
      const pageSize = Number(url.searchParams.get('pageSize') ?? '20');
      const filtered = courses
        .filter((course) => categoryId === null || course.categoryId === categoryId)
        .filter((course) => q === '' || normalize(course.title).includes(q));
      if (sort === 'priceDesc') {
        filtered.reverse();
      }
      sendJson(response, {
        items: filtered.slice((pageNumber - 1) * pageSize, pageNumber * pageSize),
        pageNumber,
        pageSize,
        totalCount: filtered.length,
      });
      return;
    }
    response.writeHead(404);
    response.end();
  })
  .listen(PORT, '127.0.0.1');
