# 注意事项

## 1.将dll放入unity中assets/Plugins 目录下

## 2.调用方法是都需要一个对应类的指针 表示调用哪个里面的方法

## 3.指针通过creatXXX来获取 获取到的指针为intptr 没有指定类型，注意分别，传入类型不一致指针会报错

## 4.dll中的方法都需要添加 [DllImport("Pack3d")]特性来读取，通过函数名称找到的，建议不要改变函数名称

## 5.unity中写自己的类和dll中的类转换时，需要在自己的类前面加[StructLayout(LayoutKind.Sequential)]特性 表示这个类为托管类

## 6.区分部分指针表示数组问题

## 7.使用方法在start中写出
