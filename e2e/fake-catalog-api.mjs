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

// Giỏ hàng giả theo từng access token (mỗi test dùng token riêng nên không dùng chung dữ liệu).
// Token chứa "owner" thì Học viên đã có Enrollment của OWNED_COURSE_SLUG.
const OWNED_COURSE_SLUG = 'khoa-hoc-2';
const carts = new Map();

function readCart(token) {
  if (!carts.has(token)) {
    carts.set(token, { courseIds: [], couponCode: null });
  }
  return carts.get(token);
}

function toCartDto(cart) {
  const items = cart.courseIds
    .map((courseId) => courses.find((course) => course.courseId === courseId))
    .filter((course) => course !== undefined)
    .map((course) => ({
      courseId: course.courseId,
      title: course.title,
      slug: course.slug,
      price: course.price,
      thumbnailUrl: null,
      instructorDisplayName: course.instructorDisplayName,
    }));
  const listTotal = items.reduce((sum, item) => sum + item.price, 0);
  const discountAmount = cart.couponCode === null ? 0 : Math.floor(listTotal * 0.1);
  return {
    items,
    couponCode: cart.couponCode,
    listTotal,
    discountAmount,
    finalPrice: listTotal - discountAmount,
    couponIssue: null,
  };
}

function readBody(request) {
  return new Promise((resolve) => {
    let raw = '';
    request.on('data', (chunk) => {
      raw += chunk;
    });
    request.on('end', () => {
      resolve(raw === '' ? {} : JSON.parse(raw));
    });
  });
}

function sendProblem(response, errorCode) {
  response.writeHead(400, { 'Content-Type': 'application/problem+json' });
  response.end(JSON.stringify({ status: 400, errorCode }));
}

// Đơn giả theo access token. Token chứa "slow" thì Đơn Mới trả 429 cho Mã QR. Test đổi trạng thái Đơn qua
// POST /__test/orders/{orderId}/status (không cần token), khóa của Đơn Đã thanh toán hiện ở Khóa học của tôi.
const orders = new Map();

function toOrderDto(order) {
  return {
    orderId: order.orderId,
    orderCode: order.orderCode,
    status: order.status,
    items: order.courses.map((course) => ({
      courseId: course.courseId,
      courseTitle: course.title,
      price: course.price,
      finalPrice: course.price,
    })),
    couponCode: null,
    listTotal: order.total,
    discountAmount: 0,
    finalPrice: order.total,
    createdAt: order.createdAt,
    expiresAt: order.expiresAt,
  };
}

function handleOrdersApi(request, response, url, token) {
  const orderMatch = /^\/api\/v1\/orders\/([^/]+?)(\/payment)?$/.exec(url.pathname);
  if (url.pathname === '/api/v1/orders' && request.method === 'POST') {
    const cart = readCart(token);
    if (cart.courseIds.length === 0) {
      sendProblem(response, 'CART_EMPTY');
      return true;
    }
    const key = request.headers['idempotency-key'] ?? '';
    const existing = [...orders.values()].find(
      (order) => order.token === token && order.idempotencyKey === key,
    );
    if (existing !== undefined) {
      sendJson(response, toOrderDto(existing));
      return true;
    }
    const orderCourses = cart.courseIds.map((courseId) =>
      courses.find((course) => course.courseId === courseId),
    );
    const orderId = `don-${String(orders.size + 1)}-${token}`;
    const order = {
      orderId,
      token,
      idempotencyKey: key,
      orderCode: `E2E${String(orders.size + 1).padStart(7, '0')}`,
      status: 'New',
      courses: orderCourses,
      total: orderCourses.reduce((sum, course) => sum + course.price, 0),
      createdAt: new Date().toISOString(),
      expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    };
    orders.set(orderId, order);
    cart.courseIds = [];
    cart.couponCode = null;
    sendJson(response, toOrderDto(order));
    return true;
  }
  if (url.pathname === '/api/v1/orders' && request.method === 'GET') {
    const mine = [...orders.values()].filter((order) => order.token === token).reverse();
    const pageNumber = Number(url.searchParams.get('pageNumber') ?? '1');
    const pageSize = Number(url.searchParams.get('pageSize') ?? '20');
    sendJson(response, {
      items: mine.slice((pageNumber - 1) * pageSize, pageNumber * pageSize).map(toOrderDto),
      pageNumber,
      pageSize,
      totalCount: mine.length,
    });
    return true;
  }
  if (orderMatch === null) {
    return false;
  }
  const order = orders.get(decodeURIComponent(orderMatch[1]));
  if (order === undefined || order.token !== token) {
    response.writeHead(404);
    response.end();
    return true;
  }
  if (orderMatch[2] === undefined) {
    sendJson(response, toOrderDto(order));
    return true;
  }
  if (token.includes('slow')) {
    response.writeHead(429, { 'Content-Type': 'application/problem+json' });
    response.end(JSON.stringify({ status: 429, errorCode: 'RATE_LIMITED' }));
    return true;
  }
  if (order.status !== 'New') {
    sendProblem(response, 'ORDER_NOT_PAYABLE');
    return true;
  }
  sendJson(response, {
    orderId: order.orderId,
    orderCode: order.orderCode,
    amount: order.total,
    transferContent: order.orderCode,
    qrPayload: '000201',
    bankBin: '970436',
    accountNumber: '0011223344',
    accountName: 'TEDU MARKET',
    expiresAt: order.expiresAt,
  });
  return true;
}

async function handleTestApi(request, response, url) {
  const match = /^\/__test\/orders\/([^/]+)\/status$/.exec(url.pathname);
  if (match === null || request.method !== 'POST') {
    return false;
  }
  const order = orders.get(decodeURIComponent(match[1]));
  const body = await readBody(request);
  if (order === undefined) {
    response.writeHead(404);
    response.end();
    return true;
  }
  order.status = body.status;
  sendJson(response, toOrderDto(order));
  return true;
}

// Trang học: Bài 1 xem thử (Sẵn sàng), Bài 2 phải mua (Sẵn sàng), Bài 3 Lỗi, Bài 4 Đang xử lý.
const LEARNING_LESSONS = [
  {
    lessonId: 'l1',
    lessonTitle: 'Bài mở đầu',
    lessonOrder: 1,
    isPreview: true,
    videoProcessingStatus: 'Ready',
  },
  {
    lessonId: 'l2',
    lessonTitle: 'Bài chính',
    lessonOrder: 2,
    isPreview: false,
    videoProcessingStatus: 'Ready',
  },
  {
    lessonId: 'l3',
    lessonTitle: 'Bài bị lỗi video',
    lessonOrder: 3,
    isPreview: false,
    videoProcessingStatus: 'Failed',
  },
  {
    lessonId: 'l4',
    lessonTitle: 'Bài đang xử lý',
    lessonOrder: 4,
    isPreview: false,
    videoProcessingStatus: 'Processing',
  },
];
const playbackRequests = [];
const videoErrorReports = [];

function handleLearningApi(request, response, url) {
  if (url.pathname === '/__test/playback-requests') {
    sendJson(response, playbackRequests);
    return true;
  }
  const token = (request.headers.authorization ?? '').replace('Bearer ', '');
  const learningMatch = /^\/api\/v1\/courses\/([^/]+)\/learning$/.exec(url.pathname);
  if (learningMatch !== null) {
    const course = courses.find((item) => item.courseId === learningMatch[1]);
    if (course === undefined) {
      response.writeHead(404);
      response.end();
      return true;
    }
    sendJson(response, {
      courseId: course.courseId,
      title: course.title,
      slug: course.slug,
      hasEnrollment: token.includes('owner') && course.slug === OWNED_COURSE_SLUG,
      lessons: LEARNING_LESSONS.map((lesson) => ({
        ...lesson,
        hasReportedVideoError: videoErrorReports.some(
          (report) => report.token === token && report.lessonId === lesson.lessonId,
        ),
      })),
    });
    return true;
  }
  const lessonMatch =
    /^\/api\/v1\/courses\/([^/]+)\/lessons\/([^/]+)\/(playback-token|video-error-reports)$/.exec(
      url.pathname,
    );
  if (lessonMatch === null || request.method !== 'POST') {
    return false;
  }
  const [, courseId, lessonId, action] = lessonMatch;
  if (action === 'playback-token') {
    playbackRequests.push({ courseId, lessonId, hasToken: token !== '' });
    sendJson(response, {
      playlistUrl: `/api/v1/video-playback/token-${lessonId}/playlist.m3u8`,
      expiresAt: new Date(Date.now() + 4 * 3600 * 1000).toISOString(),
    });
    return true;
  }
  if (token === '') {
    response.writeHead(401);
    response.end();
    return true;
  }
  videoErrorReports.push({ courseId, lessonId, token });
  sendJson(response, { videoErrorReportId: `r${String(videoErrorReports.length)}` });
  return true;
}

async function handleStudentApi(request, response, url) {
  if (
    url.pathname !== '/api/v1/my-courses' &&
    !url.pathname.startsWith('/api/v1/cart') &&
    !url.pathname.startsWith('/api/v1/orders')
  ) {
    return false;
  }
  const token = (request.headers.authorization ?? '').replace('Bearer ', '');
  if (token === '') {
    response.writeHead(401);
    response.end();
    return true;
  }
  if (url.pathname === '/api/v1/my-courses') {
    const paidCourses = [...orders.values()]
      .filter((order) => order.token === token && order.status === 'Paid')
      .flatMap((order) => order.courses);
    const owned = [
      ...courses.filter((course) => token.includes('owner') && course.slug === OWNED_COURSE_SLUG),
      ...paidCourses,
    ];
    sendJson(
      response,
      owned.map((course) => ({
        courseId: course.courseId,
        title: course.title,
        slug: course.slug,
        thumbnailUrl: null,
        instructorDisplayName: 'Giảng viên E2E',
        enrolledAt: new Date().toISOString(),
      })),
    );
    return true;
  }
  if (url.pathname.startsWith('/api/v1/orders')) {
    return handleOrdersApi(request, response, url, token);
  }
  const cart = readCart(token);
  const itemMatch = /^\/api\/v1\/cart\/items\/([^/]+)$/.exec(url.pathname);
  if (url.pathname === '/api/v1/cart/items' && request.method === 'POST') {
    const body = await readBody(request);
    const course = courses.find((item) => item.courseId === body.courseId);
    if (token.includes('owner') && course?.slug === OWNED_COURSE_SLUG) {
      sendProblem(response, 'COURSE_ALREADY_OWNED');
      return true;
    }
    if (!cart.courseIds.includes(body.courseId)) {
      cart.courseIds.push(body.courseId);
    }
  } else if (itemMatch !== null && request.method === 'DELETE') {
    cart.courseIds = cart.courseIds.filter((courseId) => courseId !== itemMatch[1]);
  } else if (url.pathname === '/api/v1/cart/coupon' && request.method === 'PUT') {
    const body = await readBody(request);
    if (String(body.code).toUpperCase() === 'HETHAN') {
      sendProblem(response, 'COUPON_EXPIRED');
      return true;
    }
    cart.couponCode = String(body.code).toUpperCase();
  } else if (url.pathname === '/api/v1/cart/coupon' && request.method === 'DELETE') {
    cart.couponCode = null;
  }
  sendJson(response, toCartDto(cart));
  return true;
}

http
  .createServer(async (request, response) => {
    const url = new URL(request.url ?? '/', `http://127.0.0.1:${String(PORT)}`);
    if (
      (await handleTestApi(request, response, url)) ||
      handleLearningApi(request, response, url) ||
      (await handleStudentApi(request, response, url))
    ) {
      return;
    }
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
    if (url.pathname.startsWith('/api/v1/video-playback/')) {
      response.writeHead(200, {
        'Content-Type': 'application/vnd.apple.mpegurl',
        'Access-Control-Allow-Origin': '*',
      });
      response.end('#EXTM3U\n#EXT-X-ENDLIST\n');
      return;
    }
    const detailMatch = /^\/api\/v1\/courses\/([^/]+)$/.exec(url.pathname);
    if (detailMatch !== null) {
      const course = courses.find((item) => item.slug === detailMatch[1]);
      if (course === undefined) {
        response.writeHead(404);
        response.end();
        return;
      }
      sendJson(response, {
        courseId: course.courseId,
        title: course.title,
        slug: course.slug,
        description: `Mô tả riêng của ${course.title}.`,
        price: course.price,
        thumbnailUrl: null,
        categoryId: course.categoryId,
        categoryName: course.categoryName,
        instructor: {
          instructorProfileId: course.instructorProfileId,
          displayName: course.instructorDisplayName,
          biography: 'Giảng dạy lập trình hơn 10 năm.',
          avatarUrl: null,
        },
        lessons: [
          { lessonId: 'l1', lessonTitle: 'Bài mở đầu', lessonOrder: 1, isPreview: true },
          { lessonId: 'l2', lessonTitle: 'Bài chính', lessonOrder: 2, isPreview: false },
        ],
      });
      return;
    }
    response.writeHead(404);
    response.end();
  })
  .listen(PORT, '127.0.0.1');
