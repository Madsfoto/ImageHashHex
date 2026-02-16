using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;

namespace ImageHashHex
{
    internal class Program
    {
        // The hashing part (aka all below) is borrowed from https://github.com/juliasin/SimilarByHashes

        static public UInt64 aHash(Bitmap img)
        {
            //Bitmap bmp = BitmapImage2Bitmap(img);
            Bitmap bmp = img;
            bmp = ResizeImage(bmp, new System.Drawing.Size(8, 8));
            bmp = GreyScalling(bmp);
            double[,] k = Matrix(bmp);
            BitArray bits = SetOfBits1(k);
            UInt64 hash = Hash(bits);
            return hash;
        }

        static public UInt64 pHash(Bitmap img)
        {
            Bitmap bmp = img;
            bmp = ResizeImage(bmp, new System.Drawing.Size(32, 32));
            bmp = GreyScalling(bmp);
            double[,] k = Matrix(bmp);
            double[,] dct = DCT(k);
            double[,] reduce = Reduce(dct, 8);
            BitArray bits = SetOfBits1(reduce);
            UInt64 hash = Hash(bits);
            return hash;
        }

        static public UInt64 dHash(Bitmap img)
        {
            Bitmap bmp = img;
            bmp = ResizeImage(bmp, new System.Drawing.Size(9, 8));
            bmp = GreyScalling(bmp);
            double[,] k = Matrix(bmp);
            double[,] difmatr = differenceMatrix(k);
            BitArray bits = SetOfBitsDHash(difmatr);
            UInt64 hash = Hash(bits);
            return hash;
        }

        static public UInt64 gHash(Bitmap img)
        {
            Bitmap bmp = img;
            bmp = ResizeImage(bmp, new System.Drawing.Size(32, 32));
            bmp = GreyScalling(bmp);
            double[,] k = Matrix(bmp);
            BitArray bits = SetOfBitsGHash(k);
            UInt64 hash = Hash(bits);
            return hash;
        }


        static public BitArray SetOfBitsGHash(double[,] d)
        {
            int s = d.GetLength(0);
            double[] sumcols = new double[s];
            for (int j = 0; j < s; j++)
            {
                for (int i = 0; i < s; i++)
                {
                    sumcols[j] += d[i, j];
                }
            }
            double[] sumrows = new double[s];
            for (int i = 0; i < s; i++)
            {
                for (int j = 0; j < s; j++)
                {
                    sumrows[i] += d[i, j];
                }
            }
            BitArray arr = new BitArray(64);
            int k = 63;
            for (int i = 0; i < sumcols.Length - 1; i++)
            {
                if (sumcols[i] > sumcols[i + 1]) arr[k] = true; else arr[k] = false;
                k--;
            }
            if (sumcols[sumcols.Length - 1] > sumcols[0]) arr[k] = true; else arr[k] = false;
            k--;
            for (int i = 0; i < sumrows.Length - 1; i++)
            {
                if (sumrows[i] > sumrows[i + 1]) arr[k] = true; else arr[k] = false;
                k--;
            }
            if (sumrows[sumrows.Length - 1] > sumrows[0]) arr[k] = true; else arr[k] = false;
            k--;

            return arr;
        }

        static public double[,] differenceMatrix(double[,] d)
        {
            double[,] difmatr = new double[8, 8];
            for (int i = 0; i < 8; i++)
            {
                for (int j = 0; j < 8; j++)
                {
                    difmatr[i, j] = d[i, j + 1] - d[i, j];
                }
            }
            return difmatr;
        }

        static public BitArray SetOfBitsDHash(double[,] y)
        {
            BitArray arr = new BitArray(8 * 8); int k = 0;
            for (int i = 0; i < 8; i++)
            {
                for (int j = 0; j < 8; j++)
                {
                    if (y[i, j] > 0) arr[k] = true; else arr[k] = false;
                    k++;
                }
            }
            return arr;
        }

        static public double[,] DCT(double[,] matrix)
        {
            int size = matrix.GetLength(0);
            double[,] resultmatr = new double[size, size];
            for (int u = 0; u < size; u++)
            {
                for (int v = 0; v < size; v++)
                {
                    double result = 0d;
                    for (int i = 0; i < size; i++)
                    {
                        for (int j = 0; j < size; j++)
                        {
                            result += (Alpha(i) * Alpha(j) * Math.Cos(((Math.PI * u) / (2 * size)) * (2 * i + 1)) * Math.Cos(((Math.PI * v) / (2 * size)) * (2 * j + 1)) * matrix[i, j]);
                        }
                    }
                    resultmatr[u, v] = Math.Round((result * 2 / Math.Sqrt(size * size)) * (1d / size + 1d / size));
                }
            }
            return resultmatr;
        }

        static private double Alpha(int u)
        {
            if (u == 0)
                return 1 / Math.Sqrt(2);
            else
                return 1;
        }

        static public double[,] Reduce(double[,] resultmatr, int newsize)
        {
            // double[,] tmp = new double[oldsize, oldsize];
            double[,] reducematrix = new double[newsize, newsize];
            for (int i = 0; i < newsize; i++)
            {
                for (int j = 0; j < newsize; j++)
                {
                    reducematrix[i, j] = resultmatr[i, j];
                }
            }
            return reducematrix;
        }

        static public Int64 Hamming(UInt64 x, UInt64 y)
        {
            Int64 dist = 0;
            UInt64 val = x ^ y;

            // Count the number of bits set
            while (val != 0)
            {
                // A bit is set, so increment the count and clear the bit
                dist++;
                val &= val - 1;
            }

            // Return the number of differing bits
            return dist;
        }

        static public BitArray SetOfBits1(double[,] cl)
        {
            int size = cl.GetLength(0);
            double avg = 0;
            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    avg += cl[i, j];
                }
            }
            avg = avg / (size * size);
            BitArray arr = new BitArray(size * size); int k = 0;
            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    if (cl[i, j] < avg) arr[k] = false; else arr[k] = true;
                    k++;
                }
            }
            return arr;
        }

        static public UInt64 Hash(BitArray arr)
        {
            var bytes = new byte[8];
            arr.CopyTo(bytes, 0);
            UInt64 hash = BitConverter.ToUInt64(bytes, 0);
            return hash;
        }

        static public Bitmap ResizeImage(Bitmap imgToResize, System.Drawing.Size size)
        {
            return new Bitmap(imgToResize, size);
        }

        static public Bitmap GreyScalling(Bitmap c)
        {
            Bitmap d = new Bitmap(c.Width, c.Height);
            for (int i = 0; i < c.Width; i++)
            {
                for (int x = 0; x < c.Height; x++)
                {
                    System.Drawing.Color oc = c.GetPixel(i, x);
                    int grayScale = (int)((oc.R * 0.3) + (oc.G * 0.59) + (oc.B * 0.11));
                    System.Drawing.Color nc = System.Drawing.Color.FromArgb(oc.A, grayScale, grayScale, grayScale);
                    d.SetPixel(i, x, nc);
                }
            }
            return d;
        }

        static public double[,] Matrix(Bitmap b)
        {
            System.Drawing.Color[,] clrs = new System.Drawing.Color[b.Height, b.Width];
            double[,] d = new double[b.Height, b.Width];
            for (int i = 0; i < b.Height; i++)
                for (int j = 0; j < b.Width; j++)
                {
                    clrs[i, j] = b.GetPixel(j, i);
                    d[i, j] = clrs[i, j].B;
                }
            return d;

        }

        // End of borrowed code.

        static public string Uint64ToHex(UInt64 hash)
        {
            return hash.ToString("X16");
        }

        static public UInt64 ActualHash(string hash, Bitmap bm)
        {
            if (hash == "aHash")
            {
                return aHash(bm);
            }
            else if (hash == "dHash")
            {
                return dHash(bm);
            }
            else if (hash == "gHash")
            {
                return gHash(bm);
            }
            else if (hash == "pHash")
            {
                return pHash(bm);
            }
            else
            {
                Console.WriteLine("Invalid hash type specified. Defaulting to pHash.");
                return 0;
            }

        }


        static void Main(string[] args)
        {
            string Currentdir = Directory.GetCurrentDirectory();
            string SearchPattern = "*.jpg";
            string[] files = Directory.GetFiles(Currentdir, SearchPattern);

            // valud options: aHash, dHash, gHash, pHash
            string TypeOfHash = "aHash";

            DateTime now = DateTime.Now;
            Console.WriteLine(now);

            //StreamWriter SW = new StreamWriter("1hashes.txt", true);
            StreamWriter SWDupes = new StreamWriter("1dupes.txt", true);
            ConcurrentBag<string> hashcb = new ConcurrentBag<string>();
            ConcurrentBag<string> hashcbDupes = new ConcurrentBag<string>();
            ConcurrentBag<string> hashcbDupeHashes = new ConcurrentBag<string>();
            // Make text file
            // for all image files in current folder, make ahash (or one of the other hashes), convert to hex, and write the hash to the text file above with filename, hash.

            Parallel.ForEach(files, currentFile =>
             {
                 string actualCurrentFile = currentFile.Remove(0, Directory.GetCurrentDirectory().Count() + 1);
                 Bitmap bm = new Bitmap(currentFile);
                 UInt64 currentHashUInt64 = ActualHash(TypeOfHash, bm);
                 bm.Dispose();
                 string hex = Uint64ToHex(currentHashUInt64);
                 if(hashcbDupeHashes.Contains(hex))
                 {
                     hashcbDupes.Add("del "+actualCurrentFile);
                 }
                 else
                 {
                        hashcbDupeHashes.Add(hex);
                 }
                 hashcb.Add(actualCurrentFile + ";'" + hex);
                 
                 
                 
             });

            foreach (var item in hashcb)
            {
                //SW.WriteLine(item);
            }

            foreach (var item in hashcbDupes)
            {
                SWDupes.WriteLine(item);
            }


            //foreach (var currentFile in files)
            //{
            //    string actualCurrentFile = currentFile.Remove(0, Directory.GetCurrentDirectory().Count() + 1);
            //     Bitmap bm = new Bitmap(currentFile);

            //    UInt64 currentHashUInt64 = 0;

            //    currentHashUInt64 = ActualHash(TypeOfHash, bm);


            //    bm.Dispose();
            //   SW.WriteLine(actualCurrentFile + ";" + Uint64ToHex(currentHashUInt64));
            //}

            DateTime afterWork = DateTime.Now;
            Console.WriteLine("Finished at " + afterWork);
            //SW.Close();
            SWDupes.Close();
        }
    }
}
