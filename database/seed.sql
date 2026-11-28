INSERT INTO "Students"
("StudentCode", "FullName", "ClassName")
VALUES
('SV001', 'Nguyễn Văn An', 'CNTT K23A'),
('SV002', 'Trần Thị Mai', 'CNTT K23A'),
('SV003', 'Lê Văn Nam', 'CNTT K23B'),
('SV004', 'Phạm Thị Linh', 'CNTT K23B'),
('SV005', 'Hoàng Văn Minh', 'CNTT K23A')
ON CONFLICT ("StudentCode") DO NOTHING;

INSERT INTO "Courses"
("CourseCode", "CourseName", "Lecturer",
"Credits", "Capacity", "RegisteredCount")
VALUES
('HP001', 'Lập trình hướng đối tượng', 'Nguyễn Văn Hùng', 3, 50, 0),
('HP002', 'Phát triển ứng dụng phân tán', 'Trần Văn Hải', 3, 40, 0),
('HP003', 'Cơ sở dữ liệu', 'Lê Thị Lan', 3, 45, 0),
('HP004', 'Mạng máy tính', 'Phạm Văn Bình', 3, 40, 0),
('HP005', 'Phân tích thiết kế hệ thống', 'Hoàng Thị Hoa', 2, 50, 0),
('HP006', 'Kiểm thử đăng ký đồng thời', 'Nguyễn Văn Hùng', 2, 2, 0),
('HP007', 'Kiểm thử lớp hết chỗ', 'Trần Văn Hải', 2, 1, 0)
ON CONFLICT ("CourseCode") DO NOTHING;