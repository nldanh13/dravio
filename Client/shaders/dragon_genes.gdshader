shader_type spatial;
// Da rồng theo gen ngoại hình. Alpha của màu đỉnh là vùng (0 giữ nguyên, 0,25 mắt, 0,5 bụng tới 1 da);
// UV là chỗ trên thân: x dọc sống lưng 0..1, đầu là số âm; y từ sống lưng 0 xuống bụng 1.
render_mode specular_disabled;

#include "dragon_genes.gdshaderinc"
